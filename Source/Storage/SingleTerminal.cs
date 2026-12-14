using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader.IO;

namespace AEBeyondDimensions;

internal static class SingleTerminal
{
    private static readonly Dictionary<Guid,Point16> last=new();
    private static Player? current;
    private static TeamBank? active;
    internal static byte Color {get;private set;}
    internal static bool Selected=>active!=null;
    // Keep the live bank out of the destination world's save. Only the original
    // controller may reclaim it when Subworld Library reloads the main world.
    private sealed record Trip(string Token, Guid World, Guid Owner, Guid Pair, string Key, byte Color, TeamBank Bank);
    private static Trip trip;
    private static bool arriving;
    internal static bool Remote => trip!=null && active==trip.Bank && visiting;
    private static bool visiting;
    internal static bool Connected(Guid pair)=>Remote && trip.Pair==pair;
    internal static string Depart(){
        // The library invokes the same hook again on the way back.
        if(visiting && trip!=null){
            if(Remote)Capture();
            return trip.Token;
        }
        trip=null;
        if(current==null || current!=Main.LocalPlayer || active==null || !current.GetModPlayer<TerminalStorage>().Unlocked)return "";
        var owner=current.GetModPlayer<TeamIdentity>().Key;
        var pair=current.GetModPlayer<TerminalMagnet>().TerminalPair;
        if(!QuantumLinks.Linked(pair) || !last.TryGetValue(owner,out var a) ||
           !ControllerBinding.TryTile(a.X,a.Y,out var tile) || tile!=a)return "";
        string key=Color==0?ControllerBinding.Neutral(a):TeamWorld.KeyFor(Color,owner);
        if(!TeamWorld.Banks.TryGetValue(key,out var bank) || bank!=active)return "";
        Capture();
        trip=new(Guid.NewGuid().ToString("N"),Main.ActiveWorldFileData.UniqueId,owner,pair,key,Color,active);
        return trip.Token;
    }
    internal static void Arrive(string token,bool subworld){
        arriving=trip!=null && token==trip.Token;
        visiting=arriving && subworld;
    }
    internal static void Restore(Player player){
        if(arriving && trip!=null && trip.Owner==player.GetModPlayer<TeamIdentity>().Key){
            arriving=false;
            if(visiting){
                if(trip.Pair==player.GetModPlayer<TerminalMagnet>().TerminalPair){
                    Color=trip.Color;
                    Attach(player,trip.Bank);
                    return;
                }
            }else if(Main.ActiveWorldFileData.UniqueId==trip.World &&
                TeamWorld.Banks.TryGetValue(trip.Key,out var original) && original.ControllerId==trip.Bank.ControllerId){
                TeamWorld.Banks[trip.Key]=trip.Bank;
            }
        }
        trip=null;visiting=arriving=false;
        if(last.TryGetValue(player.GetModPlayer<TeamIdentity>().Key,out var a) &&
           ControllerBinding.TryTile(a.X,a.Y,out var tile) && a==tile)Select(player,a);
    }
    // A controller item carries only the bank identity. Contents stay in this world.
    internal static void Relocate(Player player,Point16 destination,Guid linked){
        if(Main.netMode!=NetmodeID.SinglePlayer)return;
        Capture();
        string target=ControllerBinding.Neutral(destination);
        var banks=TeamWorld.Banks;
        if(banks.TryGetValue(target,out var existing) &&
           (existing.Stock.Count>0 || existing.Stations.Count>0 || existing.Orders.Count>0))return;
        var candidates=new List<(Point16 Anchor,string Key,TeamBank Bank)>();
        foreach(var (key,bank) in banks){
            var parts=key.Split('/');
            if(parts.Length!=3 || parts[0]!="controller" || !short.TryParse(parts[1],out var x) || !short.TryParse(parts[2],out var y))continue;
            var anchor=new Point16(x,y);
            if(anchor==destination || ControllerBinding.TryTile(x,y,out var live) && live==anchor)continue;
            if(bank.Stock.Count!=0 || bank.Stations.Count!=0 || bank.Orders.Count!=0)candidates.Add((anchor,key,bank));
        }
        var choice=linked==Guid.Empty ? default : candidates.Find(c=>c.Bank.ControllerId==linked);
        if(linked==Guid.Empty){
            if(last.TryGetValue(player.GetModPlayer<TeamIdentity>().Key,out var prior))choice=candidates.Find(c=>c.Anchor==prior);
            if(choice.Bank==null && candidates.Count==1)choice=candidates[0];
        }
        if(choice.Bank==null)return;
        banks.Remove(choice.Key);
        banks[target]=choice.Bank;
        foreach(var owner in last.Where(p=>p.Value==choice.Anchor).Select(p=>p.Key).ToArray())last[owner]=destination;
    }

    internal static void Select(Player player,Point16 a){
        var id=player.GetModPlayer<TeamIdentity>().Key;
        Color=ControllerBinding.ColorAt(a);
        string key=Color==0?ControllerBinding.Neutral(a):TeamWorld.KeyFor(Color,id);
        if(!TeamWorld.Banks.TryGetValue(key,out var bank))TeamWorld.Banks[key]=bank=new();
        last[id]=a;
        if(current==player && active==bank)return;
        current?.GetModPlayer<TerminalBench>().Refund();
        Capture();TerminalCursor.Clear();
        Attach(player,bank);
    }
    private static void Attach(Player player,TeamBank bank){
        current=player;active=bank;
        player.GetModPlayer<TerminalStorage>().SelectStock(bank);
        player.GetModPlayer<TerminalWorkArea>().SelectStations(bank);
        player.GetModPlayer<TerminalOrders>().SelectOrders(bank);
    }
    internal static void MergeLegacy(){
        if(current==null || active==null || Remote)return;
        var transfer=current.GetModPlayer<LegacyStockTransfer>();
        if(!transfer.HasWork)return;
        var a=last[current.GetModPlayer<TeamIdentity>().Key];
        string key=Color==0?ControllerBinding.Neutral(a):TeamWorld.KeyFor(Color,Guid.Empty);
        lock(LegacyStockTransfer.WorldGate){
            Capture();
            if(transfer.MergeSingle(key,active))current.GetModPlayer<TerminalStorage>().SelectStock(active);
        }
    }
    private static void Capture(){
        if(current==null || active==null)return;
        active.Stock=current.GetModPlayer<TerminalStorage>().Slots.Where(i=>!i.IsAir).ToList();
        current.GetModPlayer<TerminalOrders>().CaptureOrders(active);
    }
    internal static void Save(TagCompound tag){
        if(Main.netMode==NetmodeID.SinglePlayer)Capture();
        tag["lastControllers"]=last.Select(p=>new TagCompound{["id"]=p.Key.ToString("N"),["x"]=(int)p.Value.X,["y"]=(int)p.Value.Y}).ToList();
    }
    internal static void Load(TagCompound tag){
        foreach(var row in tag.GetList<TagCompound>("lastControllers"))
            if(Guid.TryParse(row.GetString("id"),out var id))last[id]=new Point16(row.GetInt("x"),row.GetInt("y"));
    }
    internal static void Clear(){
        if(Remote)Capture();
        current?.GetModPlayer<TerminalStorage>().ReleaseStock();
        current?.GetModPlayer<TerminalWorkArea>().ReleaseStations();
        current?.GetModPlayer<TerminalOrders>().ReleaseOrders();
        current=null;active=null;Color=0;last.Clear();
    }
}
