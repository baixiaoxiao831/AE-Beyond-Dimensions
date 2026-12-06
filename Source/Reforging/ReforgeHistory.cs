using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AEBeyondDimensions;

public sealed class ReforgeHistory : GlobalItem
{
    // Arrays are replaced on write so cloned items can safely share the old snapshot.
    private string[] seen=Array.Empty<string>();
    public override bool InstancePerEntity=>true;
    // Mod items may gain prefix eligibility from their own saved state.
    public override bool AppliesToEntity(Item entity,bool lateInstantiation) =>
        lateInstantiation && (entity.ModItem!=null || entity.CanHavePrefixes());
    private static string Key(int prefix)=>prefix>0 && prefix<PrefixID.Count ? prefix.ToString(System.Globalization.CultureInfo.InvariantCulture) :
        PrefixLoader.GetPrefix(prefix)?.FullName;

    public override void PostReforge(Item item){
        if(item.prefix<=0)return;
        var key=Key(item.prefix);
        if(key!=null && !seen.Contains(key))seen=seen.Append(key).ToArray();
    }
    internal static HashSet<int> Recorded(Item item){
        var ids=new HashSet<int>();
        if(item.TryGetGlobalItem<ReforgeHistory>(out var history))
        foreach(var key in history.seen){
            if(int.TryParse(key,out int id) && id>0 && id<PrefixID.Count)ids.Add(id);
            else if(ModContent.TryFind<ModPrefix>(key,out var prefix))ids.Add(prefix.Type);
        }
        if(ModLoader.HasMod("ImproveGame"))AddExisting(item,ids);
        return ids;
    }
    [JITWhenModsEnabled("ImproveGame")]
    private static void AddExisting(Item item,HashSet<int> ids){
        if(item.TryGetGlobalItem<ImproveGame.Common.GlobalItems.ImprovePrefixItem>(out var history))
            foreach(var entry in history.Prefixs)ids.Add(entry.PrefixId);
    }
    public override void SaveData(Item item,TagCompound tag){
        if(seen.Length>0)tag["prefixes"]=seen.ToList();
    }
    public override void LoadData(Item item,TagCompound tag)=>seen=tag.GetList<string>("prefixes").Distinct().ToArray();
    public override void NetSend(Item item,BinaryWriter writer){
        writer.Write7BitEncodedInt(seen.Length);
        foreach(var key in seen)writer.Write(key);
    }
    public override void NetReceive(Item item,BinaryReader reader){
        int count=reader.Read7BitEncodedInt();
        if((uint)count>ushort.MaxValue)throw new InvalidDataException("Invalid prefix history");
        seen=new string[count];
        for(int i=0;i<count;i++)seen[i]=reader.ReadString();
    }
}
