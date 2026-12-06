using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Creative;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace AEBeyondDimensions;

internal static class TerminalFilters
{
    private sealed record Category(string Label,string Key,int Icon,IItemEntryFilter? Filter=null);
    private static readonly Category[] categories={
        new("全部","All",ItemID.Chest),
        new("材料","Materials",ItemID.IronBar,new ItemFilters.Materials()),
        new("武器","Weapons",ItemID.IronBroadsword,new ItemFilters.Weapon()),
        new("护甲","Armor",ItemID.IronHelmet,new ItemFilters.Armor()),
        new("饰品","Accessories",ItemID.CloudinaBottle,new ItemFilters.Accessories()),
        new("工具","Tools",ItemID.IronPickaxe,new ItemFilters.Tools()),
        new("Boss召唤物","BossSummons",ItemID.SuspiciousLookingEye),
        new("消耗品","Consumables",ItemID.HealingPotion,new ItemFilters.Consumables()),
        new("建筑方块","Blocks",ItemID.GrayBrick,new ItemFilters.BuildingBlock()),
        new("家具","Furniture",ItemID.WoodenChair,new ItemFilters.Furniture())
    };
    private static readonly Regex tokens=new(@"(?:[^\s""|]|""[^""]*"")+",RegexOptions.Compiled);
    internal static bool ReadCraftable(string query,out string remainder){
        remainder=query;
        if(!query.Contains("#@",StringComparison.Ordinal))return false;
        // Keep the original Chinese shortcut, including queries typed without a separator.
        remainder=query.Replace("#@可合成项目"," ");
        if(remainder.Contains("#@craftable",StringComparison.OrdinalIgnoreCase))
            remainder=tokens.Replace(remainder,m=>m.Value.Equals("#@craftable",StringComparison.OrdinalIgnoreCase)?" ":m.Value);
        if(remainder==query)return false;
        remainder=remainder.Trim();
        return true;
    }
    private static int Index(string token)=>Array.FindIndex(categories,1,c=>token=="#"+c.Label || token.Equals("#"+c.Key,StringComparison.OrdinalIgnoreCase));
    internal static int Selected(string query){
        if(!query.Contains('#'))return 0;
        foreach(Match m in tokens.Matches(query)){int index=Index(m.Value);if(index>0)return index;}
        return 0;
    }
    internal static string Replace(string query,int index){
        string rest=tokens.Replace(query,m=>Index(m.Value)>0?"":m.Value).Trim();
        if(index==0)return rest;
        var c=categories[index];
        string tag="#"+(Terraria.Localization.Language.ActiveCulture.Name.StartsWith("zh")?c.Label:c.Key);
        return rest.Length==0?tag:rest+" "+tag;
    }
    internal static void RegisterTags(Dictionary<string,HashSet<int>> tags){
        var summons=new HashSet<int>();
        var mod=ModContent.GetInstance<ProbeMod>();
        foreach(string key in Encoding.UTF8.GetString(mod.GetFileBytes("Assets/BossSummonItems.txt")).Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)){
            if(key.Contains('/')){if(ModContent.TryFind<ModItem>(key,out var item))summons.Add(item.Type);}
            else if(ItemID.Search.TryGetId(key,out int id))summons.Add(id);
        }
        if(ModLoader.TryGetMod("BossChecklist",out var checklist) &&
            checklist.Call("GetBossInfoDictionary",mod) is Dictionary<string,Dictionary<string,object>> info)
            foreach(var entry in info.Values)
                if(entry.GetValueOrDefault("isBoss") is true && entry.GetValueOrDefault("spawnItems") is IEnumerable<int> items)summons.UnionWith(items);
        foreach(var c in categories.Skip(1)){
            var members=c.Filter==null?summons:tags[c.Filter.GetDisplayNameKey()["CreativePowers.Tab".Length..]];
            tags[c.Key]=tags[c.Label]=members;
        }
    }
    internal static bool Arrow(SpriteBatch batch,Rectangle box,bool open){
        bool hover=!PlayerInput.IgnoreMouseInterface && box.Contains(Main.MouseScreen.ToPoint());
        TerminalSkin.Panel(batch,box);
        var pixel=TextureAssets.MagicPixel.Value;
        for(int n=0;n<3;n++)batch.Draw(pixel,new Rectangle(box.Center.X-5+n*2,box.Center.Y+(open?2-n*2:n*2-2),10-4*n,2),TerminalSkin.Ink);
        if(hover){Main.LocalPlayer.mouseInterface=true;TerminalTooltip.Show(TerminalText.Get("物品分类"));}
        return hover && Main.mouseLeft && Main.mouseLeftRelease;
    }
    internal static void Row(SpriteBatch batch,Rectangle grid,string query,Action<string> apply){
        const int pitch=28;
        int active=Selected(query);
        for(int i=0;i<categories.Length;i++){
            var c=categories[i];
            var box=new Rectangle(grid.X+i*pitch,grid.Y-29,26,25);
            bool hover=!PlayerInput.IgnoreMouseInterface && box.Contains(Main.MouseScreen.ToPoint());
            if(i==active)TerminalSkin.Inset(batch,box,new Color(147,163,193));
            else TerminalSkin.Panel(batch,box);
            ItemSlot.DrawItemIcon(ContentSamples.ItemsByType[c.Icon],ItemSlot.Context.ChestItem,batch,box.Center.ToVector2(),.77f,24,hover?Color.White:Color.White*.94f);
            if(!hover)continue;
            Main.LocalPlayer.mouseInterface=true;
            TerminalTooltip.Show(TerminalText.Get(c.Label));
            if(Main.mouseLeft && Main.mouseLeftRelease){Main.mouseLeftRelease=false;TerminalSounds.PlayClick();apply(Replace(query,i));}
        }
    }
}
