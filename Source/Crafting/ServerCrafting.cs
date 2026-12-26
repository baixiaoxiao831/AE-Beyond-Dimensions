using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

internal sealed class ServerCrafting : ModSystem
{
    [ThreadStatic] private static Item crafting;

    public override void PostSetupContent()
    {
        // These builds unconditionally notify RecipeBrowserUI.instance, which is absent on a dedicated server.
        if (!Main.dedServ || !ModLoader.TryGetMod("RecipeBrowser", out var browser) ||
            (browser.Version != new Version(0,12) && browser.Version != new Version(0,12,0,3))) return;
        var method = browser.Code.GetType("RecipeBrowser.RecipeBrowserGlobalItem")?
            .GetMethod(nameof(GlobalItem.OnCreated), [typeof(Item), typeof(ItemCreationContext)]);
        if (method?.DeclaringType?.Assembly == browser.Code)
            MonoModHooks.Add(method, NotifyBrowser);
    }

    private static void NotifyBrowser(Action<GlobalItem, Item, ItemCreationContext> orig,
        GlobalItem self, Item item, ItemCreationContext context)
    {
        if (!ReferenceEquals(crafting, item)) orig(self, item, context);
    }

    internal static void OnCraft(Item output, Recipe recipe, List<Item> consumed)
    {
        var previous = crafting;
        try {
            crafting = output;
            RecipeLoader.OnCraft(output, recipe, consumed, new Item());
        }
        finally { crafting = previous; }
    }

    // Player.AdjTiles also triggers client UI hooks. Scan only the crafting neighborhood here.
    internal static void Scan(Player player)
    {
        Array.Clear(player.adjTile);
        player.alchemyTable = player.adjWater = player.adjHoney = player.adjLava = player.adjShimmer = false;
        int extra = player.ateArtisanBread ? 4 : 0;
        int cx = (int)(player.Bottom.X / 16), cy = (int)(player.Bottom.Y / 16);
        for (int x = cx-4-extra; x <= cx+4+extra; x++)
        for (int y = cy-3-extra; y < cy+3+extra; y++) {
            if (!WorldGen.InWorld(x,y)) continue;
            var tile = Main.tile[x,y];
            if (tile.HasTile) {
                int id = tile.TileType;
                TerminalWorkArea.ApplyTile(player, id);
                player.adjWater |= TileID.Sets.CountsAsWaterSource[id];
                player.adjHoney |= TileID.Sets.CountsAsHoneySource[id];
                player.adjLava |= TileID.Sets.CountsAsLavaSource[id];
                player.adjShimmer |= TileID.Sets.CountsAsShimmerSource[id];
            }
            if (tile.LiquidAmount <= 200) continue;
            switch (tile.LiquidType) {
                case LiquidID.Water: player.adjWater = true; break;
                case LiquidID.Honey: player.adjHoney = true; break;
                case LiquidID.Lava: player.adjLava = true; break;
                case LiquidID.Shimmer: player.adjShimmer = true; break;
            }
        }
    }
}
