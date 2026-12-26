using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace AEBeyondDimensions;

public sealed class LiquidSink : ModItem
{
    public override string Texture => "AEBeyondDimensions/Assets/Sink/SinkItem";

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<LiquidSinkTile>());
        Item.width = Item.height = 32;
        Item.rare = ItemRarityID.Orange;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.WoodenSink)
        .AddIngredient(ItemID.WaterBucket)
        .AddIngredient(ItemID.HoneyBucket)
        .AddIngredient(ItemID.LavaBucket)
        .AddRecipeGroup(RecipeGroupID.IronBar, 5)
        .AddTile(TileID.Anvils)
        .DisableDecraft()
        .Register();

    internal static readonly int[] Buckets = [ItemID.WaterBucket, ItemID.HoneyBucket, ItemID.LavaBucket];
    internal static bool Supplies(int type) => type is ItemID.WaterBucket or ItemID.HoneyBucket or
        ItemID.LavaBucket or ItemID.BottledWater or ItemID.BottledHoney;

    internal static Item Find(Player player, List<Item> shared = null)
    {
        var stations = shared ?? (TeamClient.Open || TeamSupply.Active && TeamClient.InventoryTeam == player.team
            ? TeamClient.Stations : player.GetModPlayer<TerminalWorkArea>().Stations);
        return stations.Find(i => !i.IsAir && i.ModItem is LiquidSink);
    }

    internal static void IncludeCounts(Player player, Dictionary<int,int> counts)
    {
        if (Find(player) == null) return;
        foreach (int id in Buckets) counts[id] = int.MaxValue;
        counts[ItemID.BottledWater] = counts[ItemID.BottledHoney] = int.MaxValue;
    }
}

public sealed class LiquidSinkTile : ModTile
{
    public override string Texture => "AEBeyondDimensions/Assets/Sink/Sink";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        var data = TileObjectData.newTile;
        data.CopyFrom(TileObjectData.Style2x2);
        data.Origin = new Point16(0,1);
        data.CoordinateHeights = [16,16];
        data.LavaDeath = false;
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<LiquidSink>());
        AddMapEntry(new Color(174,101,73), CreateMapEntryName());
    }
}
