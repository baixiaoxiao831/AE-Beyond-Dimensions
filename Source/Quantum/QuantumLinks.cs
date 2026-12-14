using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AEBeyondDimensions;

public sealed class QuantumCard : ModItem
{
    public override string Texture => "AEBeyondDimensions/Assets/Magnet/QuantumCardItem";
    public override void SetDefaults()
    {
        Item.width = Item.height = 16;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.LightRed;
    }
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Wire, 5).AddIngredient(ItemID.CrystalShard, 5)
        .AddIngredient(ItemID.SoulofLight, 2).AddIngredient(ItemID.SoulofNight, 2)
        .AddTile(TileID.MythrilAnvil).Register();
}

// The terminal end follows the character like other upgrade cards. The ring end
// belongs to its world. No stock is copied when an endpoint changes.
public sealed class QuantumLinks : ModSystem
{
    private static readonly Dictionary<Point16,Guid> rings = new();
    internal static string Text(string key, params object[] values) =>
        Language.GetTextValue("Mods.AEBeyondDimensions.Quantum." + key, values);
    internal static string Channel(Guid id) => id.ToString("N")[..8].ToUpperInvariant();
    internal static bool Linked(Guid id) => id != Guid.Empty && (rings.ContainsValue(id) || SingleTerminal.Connected(id) || (Main.netMode==NetmodeID.MultiplayerClient && TeamClient.Remote && Main.LocalPlayer.GetModPlayer<TerminalMagnet>().TerminalPair==id));
    private static int SideAt(int x,int y) =>
        TileLoader.GetTile(Main.tile[x,y].TileType) is LargeQuantumRingTile or LargeQuantumLinkTile ? 2 : 1;
    private static Point16 Anchor(int x,int y)
    {
        var t=Main.tile[x,y];
        return new Point16(x-t.TileFrameX/16,y-t.TileFrameY/16);
    }
    internal static bool Protected(int x,int y)
    {
        if (rings.Count == 0) return false;
        var a=Anchor(x,y);
        int step=SideAt(x,y);
        for(int i=-1;i<=1;i++)
            for(int j=-1;j<=1;j++)
                if(rings.ContainsKey(new Point16(a.X+i*step,a.Y+j*step))) return true;
        return false;
    }

    private static bool Center(int x,int y)
    {
        if (!WorldGen.InWorld(x,y,2)) return false;
        if(SideAt(x,y)==2)
        {
            int f=ModContent.TileType<LargeQuantumRingTile>(), l=ModContent.TileType<LargeQuantumLinkTile>();
            return QuantumBlock.Complete(x,y,l,f,2) || QuantumBlock.Complete(x,y,f,l,2);
        }
        int frame = ModContent.TileType<QuantumRingTile>(), link = ModContent.TileType<QuantumLinkTile>();
        return QuantumBlock.Complete(x,y,link,frame) || QuantumBlock.Complete(x,y,frame,link);
    }

    public override void ClearWorld() => rings.Clear();
    public override void SaveWorldData(TagCompound tag)
    {
        if (rings.Count == 0) return;
        var rows = new List<TagCompound>();
        foreach (var (p,id) in rings)
            rows.Add(new TagCompound { ["x"]=(int)p.X, ["y"]=(int)p.Y, ["pair"]=id.ToString("N") });
        tag["rings"]=rows;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        rings.Clear();
        foreach(var row in tag.GetList<TagCompound>("rings"))
        {
            int x=row.GetInt("x"), y=row.GetInt("y");
            if (WorldGen.InWorld(x,y,2) && Guid.TryParse(row.GetString("pair"),out var id) && id!=Guid.Empty)
                rings[new Point16(x,y)]=id;
        }
    }

    public override void NetSend(BinaryWriter w)
    {
        w.Write(rings.Count);
        foreach(var (p,id) in rings) { w.Write(p.X); w.Write(p.Y); w.Write(id.ToByteArray()); }
    }
    public override void NetReceive(BinaryReader r)
    {
        rings.Clear();
        int count=r.ReadInt32();
        for(int i=0;i<count;i++) rings[new Point16(r.ReadInt16(),r.ReadInt16())]=new Guid(r.ReadBytes(16));
    }

    internal static void Hover(int x,int y)
    {
        var anchor=Anchor(x,y);x=anchor.X;y=anchor.Y;
        if (!Center(x,y) && !rings.ContainsKey(new Point16(x,y))) return;
        var p=Main.LocalPlayer;
        p.noThrow=2;
        p.cursorItemIconEnabled=true;
        p.cursorItemIconID=-1;
        p.cursorItemIconText=rings.TryGetValue(new Point16(x,y),out var id)
            ? Text("Remove",Channel(id)) : Text("Install");
    }

    internal static void Use(int x,int y)
    {
        if (Main.dedServ || !Main.mouseItem.IsAir) return;
        var p=Main.LocalPlayer;
        var point=Anchor(x,y);x=point.X;y=point.Y;
        bool remove=Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift) ||
            Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift);
        if (!Center(x,y) && !rings.ContainsKey(point)) { Main.NewText(Text("Center")); return; }
        if (rings.TryGetValue(point,out var existing) && !remove)
        {
            Main.NewText(Text(p.GetModPlayer<TerminalMagnet>().TerminalPair==existing?"Matched":"Remove",Channel(existing)));
            return;
        }
        if (remove && existing==Guid.Empty) return;
        if (!remove && !p.GetModPlayer<TerminalMagnet>().HasQuantumCard) { Main.NewText(Text("NeedCard")); return; }
        Guid id=remove ? existing : (p.HeldItem.ModItem as EntangledSingularity)?.Pair ?? Guid.Empty;
        if (id==Guid.Empty) { Main.NewText(Text("Install")); return; }
        if (!remove && Linked(id)) { Main.NewText(Text("Duplicate")); return; }
        if (Main.netMode==NetmodeID.MultiplayerClient)
        {
            var packet=TeamNetwork.Packet(TeamOp.Quantum,remove ? 2 : 1);
            packet.Write(point.X);packet.Write(point.Y);packet.Write(id.ToByteArray());packet.Send();
        }
        else Change(p,point,remove,id);
    }

    private static void Change(Player p,Point16 pos,bool remove,Guid id)
    {
        int x=pos.X, y=pos.Y;
        if (!p.active || p.dead || id==Guid.Empty || !WorldGen.InWorld(x,y,2) ||
            !p.IsInTileInteractionRange(Math.Clamp((int)(p.Center.X/16),x,x+SideAt(x,y)-1),Math.Clamp((int)(p.Center.Y/16),y,y+SideAt(x,y)-1),TileReachCheckSettings.Simple)) return;
        var dock=p.GetModPlayer<TerminalMagnet>();
        if (remove)
        {
            if (!rings.TryGetValue(pos,out var stored) || stored!=id) return;
            bool free=false;
            for(int i=0;i<Main.maxItems;i++) if(!Main.item[i].active){free=true;break;}
            if(!free) return;
            var item=new Item(ModContent.ItemType<EntangledSingularity>());
            ((EntangledSingularity)item.ModItem).Pair=id;
            int slot=Item.NewItem(p.GetSource_Misc("QuantumRing"),p.Hitbox,item);
            if ((uint)slot>=Main.maxItems) return;
            rings.Remove(pos);
        }
        else
        {
            if (!Center(x,y) || rings.ContainsKey(pos) || Linked(id) || !dock.HasQuantumCard ||
                p.HeldItem.IsAir || p.HeldItem.ModItem is not EntangledSingularity held || held.Pair!=id) return;
            rings.Add(pos,id);
            if (--p.HeldItem.stack<=0) p.HeldItem.TurnToAir();
            if (Main.netMode==NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncEquipment,-1,-1,null,p.whoAmI,p.selectedItem);
        }
        if (Main.netMode==NetmodeID.Server)
        {
            var packet=TeamNetwork.Packet(TeamOp.Quantum,3);
            packet.Write(pos.X);packet.Write(pos.Y);packet.Write((remove?Guid.Empty:id).ToByteArray());packet.Send();
        }
        else Main.NewText(Text(remove?"Removed":dock.TerminalPair==id?"Matched":"Installed",Channel(id)));
    }

    internal static void Receive(BinaryReader r,int who,int op)
    {
        int left=(int)(r.BaseStream.Length-r.BaseStream.Position);
        if(Main.netMode==NetmodeID.Server && (uint)who<Main.maxPlayers)
        {
            if(op==0 && left>=17){
                var dock=Main.player[who].GetModPlayer<TerminalMagnet>();
                dock.RemoteQuantumCard=r.ReadBoolean();
                var pair= new Guid(r.ReadBytes(16));
                dock.RemotePair=dock.RemoteQuantumCard?pair:Guid.Empty;
                TeamNetwork.CardChanged(who,dock.RemotePair);
            }
            else if(op is 1 or 2 && left>=20)
                Change(Main.player[who],new Point16(r.ReadInt16(),r.ReadInt16()),op==2,new Guid(r.ReadBytes(16)));
        }
        else if(Main.netMode==NetmodeID.MultiplayerClient && op==3 && left>=20)
        {
            var point=new Point16(r.ReadInt16(),r.ReadInt16());
            var id=new Guid(r.ReadBytes(16));
            if(id==Guid.Empty) rings.Remove(point); else rings[point]=id;
        }
    }
}
