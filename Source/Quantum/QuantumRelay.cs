using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using SubworldLibrary;

namespace AEBeyondDimensions;

// Subworld Library supplies sender 256 for its private server pipe.
// World items never travel in a player-authored bridge message.
internal static class QuantumRelay
{
    private enum Op { View, Store, Take, Receipt, Rows, Denied, Mail, TooLarge }
    private sealed class Visit(int token, Guid owner, Guid channel, int team)
    {
        internal readonly Guid Id=Guid.NewGuid(), Owner=owner, Channel=channel;
        internal readonly int Token=token, Team=team;
        internal int Revision=-1, Sequence, Accepted;
        internal ulong LastReply=Main.GameUpdateCount;
        internal readonly List<TeamNetwork.ViewRow> Rows=new();
        internal TeamNetwork.ViewRow[] Visible=[];
    }
    private static readonly Dictionary<int,Visit> visits=new();
    private sealed record Delivery(Guid Owner, Item Item);
    private static readonly Dictionary<Guid,Delivery> mail=new();
    private static readonly Dictionary<Guid,ulong> processed=new();
    // Only a channel observed on the main server may open that character's bank.
    private static readonly Dictionary<Guid,(Guid Pair,int Team)> channels=new();
    internal static void Register(Guid owner,Guid pair,int team){
        if(InDimension)return;
        if(pair==Guid.Empty)channels.Remove(owner);else channels[owner]=(pair,team);
    }
    private static Mod Mod=>ModContent.GetInstance<ProbeMod>();
    internal static bool InDimension=>ModLoader.HasMod("SubworldLibrary") && IsSubworld();
    [JITWhenModsEnabled("SubworldLibrary")]
    private static bool IsSubworld()=>SubworldSystem.Current!=null;
    internal static void Reset(){visits.Clear();channels.Clear();mail.Clear();processed.Clear();}
    internal static bool Active(int who)=>visits.ContainsKey(who);
    internal static void Forget(int who)=>visits.Remove(who);
    internal static void Save(TagCompound tag){
        if(mail.Count>0)tag["quantumMail"]=mail.Select(m=>new TagCompound{
            ["ticket"]=m.Key.ToString("N"),["owner"]=m.Value.Owner.ToString("N"),["item"]=ItemIO.Save(m.Value.Item)
        }).ToList();
    }
    internal static void Load(TagCompound tag){
        foreach(var m in tag.GetList<TagCompound>("quantumMail"))
            mail[Guid.Parse(m.GetString("ticket"))]=new(Guid.Parse(m.GetString("owner")),ItemIO.Load(m.GetCompound("item")));
    }
    private static byte[] Encode(Op op,Action<BinaryWriter> fields){
        using var stream=new MemoryStream();
        using var w=new BinaryWriter(stream);
        w.Write((byte)TeamOp.QuantumBridge);w.Write((int)op);fields(w);return stream.ToArray();
    }
    [JITWhenModsEnabled("SubworldLibrary")]
    private static void Up(byte[] data)=>SubworldSystem.SendToMainServer(Mod,data);
    [JITWhenModsEnabled("SubworldLibrary")]
    private static void Down(int dimension,byte[] data)=>SubworldSystem.SendToSubserver(dimension,Mod,data);
    [JITWhenModsEnabled("SubworldLibrary")]
    private static int Dimension()=>SubworldSystem.GetIndex(SubworldSystem.Current.FullName);
    private static Guid ReadId(BinaryReader r)=>new(r.ReadBytes(16));
    private static byte[] Request(int who,Visit v,Op op,Action<BinaryWriter> extra=null)=>Encode(op,w=>{
        w.Write(Dimension());w.Write((byte)who);w.Write(v.Id.ToByteArray());w.Write(v.Owner.ToByteArray());
        w.Write(v.Channel.ToByteArray());w.Write((byte)v.Team);w.Write(v.Accepted);w.Write(v.Revision);
        extra?.Invoke(w);
    });
    internal static void Open(Player player,int token,Guid owner,Guid channel){
        int who=player.whoAmI;
        var v=visits[who]=new Visit(token,owner,channel,player.team);
        Up(Request(who,v,Op.View));
    }
    private static void Close(int who,Visit v,bool locked){
        visits.Remove(who);
        var packet=TeamNetwork.Packet(TeamOp.Closed,v.Token);packet.Write(locked);packet.Send(who);
    }
    internal static void Tick(){
        if(Main.GameUpdateCount%30!=0)return;
        foreach(var (who,v) in visits.ToArray()){
            var p=Main.player[who];
            if(!p.active){Forget(who);continue;}
            if(p.dead || p.team!=v.Team || p.GetModPlayer<TerminalMagnet>().RemotePair!=v.Channel || Main.GameUpdateCount-v.LastReply>360){Close(who,v,true);continue;}
            Up(Request(who,v,Op.View));
        }
        if(Main.GameUpdateCount%600==0)
            foreach(var id in processed.Where(k=>Main.GameUpdateCount-k.Value>3600).Select(k=>k.Key).ToArray())processed.Remove(id);
    }
    private static void Deposit(Player p,Visit v,int slot){
        if((uint)slot>=58)return;
        var item=p.inventory[slot];
        if(item.IsAir || item.favorited)return;
        var data=Request(p.whoAmI,v,Op.Store,w=>{
            w.Write(Guid.NewGuid().ToByteArray());ItemIO.Send(item,w,true,true);
        });
        if(data.Length>30000){Notice(p.whoAmI,"LargeItem");return;}
        Up(data);
        p.inventory[slot]=new();
        var packet=TeamNetwork.Packet(TeamOp.BagSlot,v.Token);
        packet.Write((byte)slot);ItemIO.Send(p.inventory[slot],packet,true);packet.Send(p.whoAmI);
        NetMessage.SendData(MessageID.SyncEquipment,-1,p.whoAmI,null,p.whoAmI,slot);
    }
    private static void DepositChecked(Player p,Visit v,BinaryReader r){
        int slot=r.ReadByte(),type=r.ReadInt32(),count=r.ReadInt32(),prefix=r.ReadInt32();
        if(slot>=58)return;
        var item=p.inventory[slot];
        if(item.type==type && item.stack==count && item.prefix==prefix)Deposit(p,v,slot);
    }
    internal static bool Handle(Player player,TeamOp op,int token,BinaryReader r){
        int who=player.whoAmI;
        if(!visits.TryGetValue(who,out var v))return false;
        if(op==TeamOp.Open){Forget(who);return false;}
        if(op==TeamOp.Subscribe)return false;
        if(op==TeamOp.Close){if(v.Token==token)Forget(who);return true;}
        if(!player.active || player.dead || player.team!=v.Team || player.GetModPlayer<TerminalMagnet>().RemotePair!=v.Channel){Close(who,v,true);return true;}
        if(v.Token!=token || v.Revision<0)return true;
        if(op==TeamOp.SweepDeposit){DepositChecked(player,v,r);return true;}
        if(op is not (TeamOp.NativeAction or TeamOp.SharedAction or TeamOp.Order or TeamOp.Page))return true;
        int seq=r.ReadInt32(),rev=r.ReadInt32();
        if(seq!=v.Accepted+1 || v.Accepted!=v.Sequence)return true;
        v.Accepted=seq;
        if(op==TeamOp.NativeAction){
            var action=(TeamOp)r.ReadByte();var tab=(TeamTab)r.ReadByte();int page=r.ReadInt32();
            if(tab==TeamTab.Stock && action==TeamOp.Deposit)DepositChecked(player,v,r);
            else if(tab==TeamTab.Stock && action==TeamOp.Withdraw){
                int offset=r.ReadByte();
                if(rev==v.Revision && page>=0 && page<=v.Visible.Length/TeamNetwork.PageSize && offset<TeamNetwork.PageSize){
                    int index=page*TeamNetwork.PageSize+offset;
                    if(index<v.Visible.Length && player.inventory.Take(50).Any(i=>i.IsAir)){
                        Up(Request(who,v,Op.Take,w=>{w.Write(Guid.NewGuid().ToByteArray());w.Write(index);}));
                        return true;
                    }
                    if(index<v.Visible.Length)Notice(who,"BagFull");
                }
            }else {
                if(action==TeamOp.Deposit){r.ReadByte();r.ReadInt32();r.ReadInt32();r.ReadInt32();}else r.ReadByte();
                Notice(who,"StorageOnly");
            }
        }else if(op==TeamOp.SharedAction){
            var action=(SharedAction)r.ReadByte();r.ReadInt32();r.ReadBoolean();
            if(action is not (SharedAction.DepositAll or SharedAction.QuickStack)){
                Notice(who,"StorageOnly");Up(Request(who,v,Op.View));return true;
            }
            var types=v.Visible.Select(x=>x.Type).ToHashSet();
            for(int i=49;i>=10;i--){
                var item=player.inventory[i];
                if(action==SharedAction.DepositAll || (!item.IsACoin && types.Contains(item.type)))Deposit(player,v,i);
            }
        }else {
            if(op==TeamOp.Order){
                r.ReadInt32();r.ReadInt32();r.ReadBoolean();r.ReadBoolean();r.ReadBoolean();InstantCraft.ReadRoute(r);
            }else if(op==TeamOp.Page){r.ReadByte();r.ReadInt32();}
            Notice(who,"StorageOnly");
        }
        Up(Request(who,v,Op.View));return true;
    }
    private static void Notice(int who,string key){
        var packet=TeamNetwork.Packet(TeamOp.QuantumNotice,0);packet.Write(key);packet.Send(who);
    }

    internal static void Bridge(BinaryReader r,int code){
        var op=(Op)code;
        if(InDimension){
            int who=r.ReadByte();var visit=ReadId(r);
            if(!visits.TryGetValue(who,out var v) || v.Id!=visit)return;
            var player=Main.player[who];
            if(!player.active || player.dead || player.team!=v.Team)return;
            if(op==Op.TooLarge){Notice(who,"LargeItem");return;}
            if(op==Op.Denied){Close(who,v,true);return;}
            if(op==Op.Mail){Deliver(who,ReadId(r),ItemIO.Receive(r,true,true));return;}
            if(op!=Op.Rows)return;
            int seq=r.ReadInt32(),revision=r.ReadInt32(),start=r.ReadInt32(),count=r.ReadUInt16();
            bool end=r.ReadBoolean();
            if(start==0)v.Rows.Clear();
            if(start>=0){
                if(start!=v.Rows.Count){Close(who,v,true);return;}
                for(int n=0;n<count;n++)v.Rows.Add(new(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadBoolean(),r.ReadInt64(),r.ReadInt64()));
            }
            if(!end)return;
            v.LastReply=Main.GameUpdateCount;
            if(start<0 && v.Revision==revision && v.Sequence==seq)return;
            if(start>=0)v.Visible=v.Rows.ToArray();
            v.Revision=revision;v.Sequence=seq;
            TeamNetwork.RemoteView(player,v.Token,seq,revision,v.Visible);
            return;
        }
        if(op==Op.Receipt){Confirm(ReadId(r),ReadId(r));return;}
        if(op is not (Op.View or Op.Store or Op.Take))return;
        int dimension=r.ReadInt32(),slot=r.ReadByte();
        Guid session=ReadId(r),owner=ReadId(r),pair=ReadId(r);
        int team=r.ReadByte(),sequence=r.ReadInt32(),revisionSeen=r.ReadInt32();
        void Reply(Op type,Action<BinaryWriter> fields)=>Down(dimension,Encode(type,w=>{
            w.Write((byte)slot);w.Write(session.ToByteArray());fields(w);
        }));
        string key=TeamWorld.KeyFor(team,owner);
        bool ok=TeamWorld.Banks.TryGetValue(key,out var bank) && TeamWorld.Unlocked.Contains(owner) && channels.GetValueOrDefault(owner)==(pair,team) && QuantumLinks.Linked(pair);
        void SendMail(Guid ticket,Item item)=>Reply(Op.Mail,w=>{w.Write(ticket.ToByteArray());ItemIO.Send(item,w,true,true);});
        if(op==Op.Store){
            var ticket=ReadId(r);var item=ItemIO.Receive(r,true,true);
            if(!processed.TryAdd(ticket,Main.GameUpdateCount))return;
            if(ok){bank.Store(item);TeamNetwork.SupplyChanged(key,bank);}
            else {mail[ticket]=new(owner,item);SendMail(ticket,item);}
            return;
        }
        if(!ok){Reply(Op.Denied,_=>{});return;}
        if(op==Op.Take){
            var ticket=ReadId(r);int index=r.ReadInt32();
            if(processed.TryAdd(ticket,Main.GameUpdateCount) && revisionSeen==bank.Revision &&
               (uint)index<bank.Stock.Count && !mail.Values.Any(m=>m.Owner==owner)){
                var item=bank.Stock[index];
                using var check=new MemoryStream();
                using var writer=new BinaryWriter(check);
                ItemIO.Send(item,writer,true,true);
                if(check.Length<30000){
                    lock(LegacyStockTransfer.WorldGate){
                        mail[ticket]=new(owner,item);bank.Stock.RemoveAt(index);bank.Batch.Remove(item);
                    }
                    TeamNetwork.Broadcast(key,bank,false);
                    SendMail(ticket,item);
                }else Reply(Op.TooLarge,_=>{});
            }
        }
        if(revisionSeen<0)
            foreach(var (ticket,m) in mail.ToArray())if(m.Owner==owner)SendMail(ticket,m.Item);
        bool full=revisionSeen!=bank.Revision;
        int size=full?bank.Stock.Count:0;
        for(int start=0;start==0 || start<size;start+=128){
            int count=Math.Min(128,size-start);
            Reply(Op.Rows,w=>{
                w.Write(sequence);w.Write(bank.Revision);w.Write(full?start:-1);w.Write((ushort)count);
                w.Write(start+count==size);
                for(int i=start;i<start+count;i++){
                    var item=bank.Stock[i];
                    w.Write(item.type);w.Write(item.stack);w.Write((int)item.prefix);w.Write(item.favorited);
                    w.Write(bank.DepositRank(item.type));w.Write(bank.Batch.Contains(item)?bank.Receipt:0L);
                }
            });
        }
    }
    internal static void DeliverLocal(Guid owner,int who){
        foreach(var (ticket,m) in mail.ToArray())if(m.Owner==owner)Deliver(who,ticket,m.Item);
    }
    private static void Deliver(int who,Guid ticket,Item item){
        var packet=TeamNetwork.Packet(TeamOp.QuantumMail,0);
        packet.Write(ticket.ToByteArray());ItemIO.Send(item,packet,true,true);packet.Send(who);
    }
    internal static void Receipt(Guid owner,Guid ticket){
        if(InDimension)Up(Encode(Op.Receipt,w=>{w.Write(owner.ToByteArray());w.Write(ticket.ToByteArray());}));
        else Confirm(owner,ticket);
    }
    private static void Confirm(Guid owner,Guid ticket){
        lock(LegacyStockTransfer.WorldGate)
            if(mail.TryGetValue(ticket,out var m) && m.Owner==owner)mail.Remove(ticket);
    }
    internal static void Client(TeamOp op,BinaryReader r){
        if(op==TeamOp.QuantumNotice){Main.NewText(QuantumLinks.Text(r.ReadString()));return;}
        Guid ticket=ReadId(r);var item=ItemIO.Receive(r,true,true);
        var p=Main.LocalPlayer;
        var receipts=p.GetModPlayer<QuantumReceipts>().Received;
        if(!receipts.Contains(ticket)){
            int slot=Array.FindIndex(p.inventory,0,50,i=>i.IsAir);
            if(slot<0){Main.NewText(QuantumLinks.Text("BagFull"));return;}
            p.inventory[slot]=item;receipts.Add(ticket);
            NetMessage.SendData(MessageID.SyncEquipment,-1,-1,null,p.whoAmI,slot);
            Recipe.FindRecipes();
        }
        var packet=TeamNetwork.Packet(TeamOp.QuantumReceipt,0);packet.Write(ticket.ToByteArray());packet.Send();
    }
}

public sealed class QuantumReceipts : ModPlayer
{
    internal readonly HashSet<Guid> Received=new();
    public override void SaveData(TagCompound tag){
        if(Received.Count>0)tag["received"]=Received.Select(t=>t.ToString("N")).ToList();
    }
    public override void LoadData(TagCompound tag){
        foreach(string value in tag.GetList<string>("received"))
            if(Guid.TryParse(value,out var ticket))Received.Add(ticket);
    }
}
