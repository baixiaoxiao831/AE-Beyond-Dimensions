using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

// Display-only rows. They never occupy a storage slot or a network inventory index.
internal static class SinkFluids
{
    private static readonly string[] keys = ["Water", "Honey", "Lava"];
    internal static readonly string Quantity = int.MaxValue.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    internal static string Name(int row) => Language.GetTextValue("Mods.AEBeyondDimensions.SinkLiquids." + keys[row]);
    internal static bool Matches(int row,string query) => query.Length == 0 ||
        Name(row).Contains(query,StringComparison.OrdinalIgnoreCase) ||
        keys[row].Contains(query,StringComparison.OrdinalIgnoreCase) ||
        Lang.GetItemNameValue(ModContent.ItemType<LiquidSink>()).Contains(query,StringComparison.OrdinalIgnoreCase);

    internal static void Surface(SpriteBatch batch,int row,Rectangle box)
    {
        // The styles in Terraria's liquid sheet differ from the world LiquidID values.
        int style = row switch { 0 => 0, 1 => 11, _ => 1 };
        batch.Draw(TextureAssets.Liquid[style].Value,box,new Rectangle(0,0,16,16),Color.White);
    }

    internal static void DrawCell(SpriteBatch batch,int row,Vector2 pos)
    {
        const int size=StoragePane.Step;
        TerminalSkin.Slot(batch,pos,size);
        Surface(batch,row,new Rectangle((int)pos.X+7,(int)pos.Y+5,32,32));
        batch.Draw(TextureAssets.MagicPixel.Value,new Rectangle((int)pos.X+5,(int)pos.Y+26,37,16),new Color(19,25,45)*.92f);
        TerminalFont.Draw(batch,"2.1B",pos+new Vector2(24,33),Color.White,.62f,.5f,.5f);
        if(!EquipmentPane.IsHovered(pos,size) || !Main.mouseItem.IsAir)return;
        Main.LocalPlayer.mouseInterface=true;
        TerminalTooltip.Show(Name(row)+"  "+Quantity,Lang.GetItemNameValue(ModContent.ItemType<LiquidSink>()));
        if(Main.mouseLeft)Main.mouseLeftRelease=false;
        if(Main.mouseRight)Main.mouseRightRelease=false;
    }
}
