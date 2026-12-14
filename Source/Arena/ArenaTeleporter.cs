using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
public sealed class ArenaTeleporterItem : ModItem
{
    public override string Texture => "AEBeyondDimensions/Assets/Controller/ArenaItem";

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<ArenaTeleporterTile>());
        Item.width = 32;
        Item.height = 22;
        Item.rare = ItemRarityID.Orange;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.FallenStar, 5)
        .AddIngredient(ItemID.Glass, 10)
        .AddRecipeGroup(QuantumRecipes.Bars, 8)
        .AddTile(TileID.MythrilAnvil)
        .AddCondition(Condition.Hardmode)
        .Register();
}

[ExtendsFromMod("SubworldLibrary")]
public sealed class ArenaTeleporterTile : ModTile
{
    public override string Texture => "AEBeyondDimensions/Assets/Controller/ArenaPad";

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = Main.tileLighted[Type] = true;
        TileID.Sets.PreventsTileRemovalIfOnTopOfIt[Type] = true;
        TileID.Sets.PreventsTileHammeringIfOnTopOfIt[Type] = true;
        TileID.Sets.PreventsTileReplaceIfOnTopOfIt[Type] = true;
        var data = TileObjectData.newTile;
        data.CopyFrom(TileObjectData.Style3x2);
        data.Origin = new Point16(1, 1);
        data.CoordinateHeights = [16, 16];
        data.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop |
            AnchorType.SolidSide | AnchorType.PlatformNonHammered, 3, 0);
        data.LavaDeath = false;
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<ArenaTeleporterItem>());
        AddMapEntry(new Color(109, 215, 226), CreateMapEntryName());
    }

    internal static bool IsReturnPad(int i, int j) =>
        ArenaTravel.BuiltSpacing > 0 && i >= Main.spawnTileX + 3 && i <= Main.spawnTileX + 5 &&
        (j == Main.spawnTileY - 1 || j == Main.spawnTileY - 2);

    public override bool CanKillTile(int i, int j, ref bool blockDamaged) => !IsReturnPad(i, j);
    public override bool CanExplode(int i, int j) => !IsReturnPad(i, j);
    public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => !IsReturnPad(i, j);

    public override bool RightClick(int i, int j)
    {
        ArenaTravel.Use(i, j);
        return true;
    }

    public override void MouseOver(int i, int j)
    {
        Main.LocalPlayer.noThrow = 2;
        Main.LocalPlayer.cursorItemIconEnabled = true;
        Main.LocalPlayer.cursorItemIconID = ModContent.ItemType<ArenaTeleporterItem>();
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = .18f;
        g = .62f;
        b = .74f;
    }
}
