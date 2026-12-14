using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace AEBeyondDimensions;

// Original textures supplied from Applied Energistics 2 19.2.20, Team AppliedEnergistics.
public sealed class QuantumRecipes : ModSystem
{
    internal const string Art = "AEBeyondDimensions/Assets/Quantum/";
    internal const string Bars = "AEBeyondDimensions:QuantumBars";

    public override void AddRecipeGroups() =>
        RecipeGroup.RegisterGroup(Bars, new RecipeGroup(
            () => Lang.GetItemNameValue(ItemID.MythrilBar) + " / " + Lang.GetItemNameValue(ItemID.OrichalcumBar),
            ItemID.MythrilBar, ItemID.OrichalcumBar));

    public override void AddRecipes()
    {
        Recipe.Create(ModContent.ItemType<QuantumRing>(), 8)
            .AddRecipeGroup(Bars, 12).AddIngredient(ItemID.CrystalShard, 10)
            .AddIngredient(ItemID.SoulofLight, 5).AddIngredient(ItemID.SoulofNight, 5)
            .AddTile(TileID.MythrilAnvil).Register();
        Recipe.Create(ModContent.ItemType<QuantumLinkChamber>())
            .AddRecipeGroup(Bars, 4).AddIngredient(ItemID.Glass, 10)
            .AddIngredient(ItemID.CrystalShard, 5).AddIngredient(ItemID.FallenStar, 5)
            .AddTile(TileID.MythrilAnvil).Register();
        Recipe.Create(ModContent.ItemType<Singularity>())
            .AddIngredient(ItemID.Obsidian, 20).AddIngredient(ItemID.CrystalShard, 10)
            .AddIngredient(ItemID.SoulofLight, 5).AddIngredient(ItemID.SoulofNight, 5)
            .AddTile(TileID.MythrilAnvil).Register();
    }

    public override void PostSetupRecipes()
    {
        if (ModLoader.TryGetMod("JustEnoughItemsTerraria", out var jei) && jei.Version >= new Version(0,1,115))
            jei.Call("RegisterExplosionRecipe",
                new (int,int)[] { (ModContent.ItemType<Singularity>(),1), (ItemID.DarkShard,1) },
                ModContent.ItemType<EntangledSingularity>(), 2);
    }
}

// AE2 sheets have no spacer rows. Terraria's default vertical animation
// subtracts two pixels of padding, clipping the lower orb.
internal sealed class QuantumFrames : DrawAnimationVertical
{
    internal QuantumFrames(int count) : base(6, count) { }

    public override Rectangle GetFrame(Texture2D texture, int frameCounterOverride = -1)
    {
        var frame = base.GetFrame(texture, frameCounterOverride);
        frame.Height = texture.Height / FrameCount;
        return frame;
    }
}

public abstract class QuantumItem : ModItem
{
    public override bool PreDrawInInventory(SpriteBatch batch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        // Match Terraria's two texture pixels per art pixel without resizing placed tiles.
        batch.Draw(Terraria.GameContent.TextureAssets.Item[Type].Value, position, frame,
            drawColor, 0f, origin, scale * 2f, SpriteEffects.None, 0f);
        return false;
    }
}

public sealed class QuantumRing : QuantumItem
{
    public override string Texture => QuantumRecipes.Art + "quantum_ring";
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<LargeQuantumRingTile>());
        Item.width = Item.height = 16;
        Item.rare = ItemRarityID.LightRed;
    }
}

public sealed class QuantumLinkChamber : QuantumItem
{
    public override string Texture => QuantumRecipes.Art + "quantum_link";
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<LargeQuantumLinkTile>());
        Item.width = Item.height = 16;
        Item.rare = ItemRarityID.LightRed;
    }
}

public abstract class QuantumBlock : ModTile
{
    protected virtual int Side => 1;
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
        TileObjectData.newTile.Width = TileObjectData.newTile.Height = Side;
        TileObjectData.newTile.Origin = new Point16(0,Side-1);
        TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
        TileObjectData.newTile.CoordinatePadding = 0;
        TileObjectData.newTile.CoordinateHeights = Side==2 ? [16,16] : [16];
        TileObjectData.newTile.UsesCustomCanPlace = false;
        TileObjectData.addTile(Type);
        RegisterItemDrop(this is QuantumRingTile ? ModContent.ItemType<QuantumRing>() : ModContent.ItemType<QuantumLinkChamber>());
        AddMapEntry(new Color(106,111,153),CreateMapEntryName());
    }

    public override bool Slope(int i, int j) => false;

    public override bool RightClick(int i,int j) { QuantumLinks.Use(i,j); return true; }
    public override void MouseOver(int i,int j) => QuantumLinks.Hover(i,j);
    public override bool CanKillTile(int i,int j,ref bool blockDamaged) => !QuantumLinks.Protected(i,j);
    public override bool CanExplode(int i,int j) => !QuantumLinks.Protected(i,j);
    public override bool CanReplace(int i,int j,int type) => !QuantumLinks.Protected(i,j);

    internal static bool Complete(int i, int j, int center, int edge, int side=1)
    {
        if (!WorldGen.InWorld(i,j,side*2)) return false;
        for (int x = -side; x < 2*side; x++)
            for (int y = -side; y < 2*side; y++)
            {
                var tile = Main.tile[i+x,j+y];
                bool core = x>=0 && y>=0 && x<side && y<side;
                if (!tile.HasUnactuatedTile || tile.TileType != (core ? center : edge) ||
                    tile.TileFrameX != (x+side)%side*16 || tile.TileFrameY != (y+side)%side*16) return false;
            }
        return true;
    }
}

public class QuantumLinkTile : QuantumBlock
{
    public override string Texture => QuantumRecipes.Art + "quantum_link";
}

public class QuantumRingTile : QuantumBlock
{
    public override string Texture => QuantumRecipes.Art + "quantum_ring";
    public override void PostDraw(int i, int j, SpriteBatch batch)
    {
        var t = Main.tile[i,j];
        if (t.IsTileInvisible || t.IsActuated || !WorldGen.InWorld(i,j,5)) return;
        int ox=t.TileFrameX/16, oy=t.TileFrameY/16;
        int ax=i-ox, ay=j-oy;
        int link = Side==2 ? ModContent.TileType<LargeQuantumLinkTile>() : ModContent.TileType<QuantumLinkTile>();
        bool found = false, corner = false;
        for (int x = -1; x <= 1 && !found; x++)
            for (int y = -1; y <= 1; y++)
            {
                bool middle = x == 0 && y == 0;
                Tile at = Main.tile[ax+x*Side,ay+y*Side];
                if (!middle && (!at.HasTile || at.TileType != link)) continue;
                if (!Complete(ax+x*Side,ay+y*Side, middle ? Type : link, middle ? link : Type,Side)) continue;
                found = true;
                corner = x*y != 0;
                break;
            }
        if (!found) return;
        string suffix = corner ? "_light_corner" : "_light";
        var art = ModContent.Request<Texture2D>(QuantumRecipes.Art+"quantum_ring"+suffix,ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        var offset = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
        batch.Draw(art, new Vector2(i*16,j*16) - Main.screenPosition + offset,
            new Rectangle(ox*8,(int)(Main.GameUpdateCount/6%32)*16+oy*8,16/Side,16/Side),
            Color.White,0f,Vector2.Zero,Side,SpriteEffects.None,0f);
    }
}

// Keep the original tile IDs intact for existing worlds.
public sealed class LargeQuantumRingTile : QuantumRingTile
{
    protected override int Side => 2;
    public override string Texture => QuantumRecipes.Art + "RingAtlas";
}

public sealed class LargeQuantumLinkTile : QuantumLinkTile
{
    protected override int Side => 2;
    public override string Texture => QuantumRecipes.Art + "LinkAtlas";
}

public sealed class Singularity : ModItem
{
    public override string Texture => QuantumRecipes.Art + "SingularityItem";
    public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type,new QuantumFrames(18));
    public override void SetDefaults()
    {
        Item.width = Item.height = 16;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.LightRed;
    }
}

public sealed class EntangledSingularity : ModItem
{
    internal Guid Pair;
    public override string Texture => QuantumRecipes.Art + "EntangledItem";
    public override void SetStaticDefaults() => Main.RegisterItemAnimation(Type,new QuantumFrames(16));
    public override void SetDefaults()
    {
        Item.width = Item.height = 16;
        Item.maxStack = 2;
        Item.rare = ItemRarityID.Pink;
    }
    public override bool CanStack(Item source) => source.ModItem is EntangledSingularity other && Pair == other.Pair;
    public override bool CanStackInWorld(Item source) => CanStack(source);
    public override void SaveData(TagCompound tag) => tag["pair"] = Pair.ToString("N");
    public override void LoadData(TagCompound tag) => Guid.TryParse(tag.GetString("pair"),out Pair);
    public override void NetSend(BinaryWriter writer) => writer.Write(Pair.ToByteArray());
    public override void NetReceive(BinaryReader reader) => Pair = new Guid(reader.ReadBytes(16));
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        if (Pair != Guid.Empty) lines.Add(new TooltipLine(Mod,"QuantumPair",
            Language.GetTextValue("Mods.AEBeyondDimensions.QuantumChannel",Pair.ToString("N")[..8].ToUpperInvariant())));
    }
}

public sealed class QuantumConversion : GlobalProjectile
{
    private const int CraftRadius = 8 * 16;
    public override void OnKill(Projectile projectile, int timeLeft)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient ||
            !(ProjectileID.Sets.Explosive[projectile.type] || projectile.aiStyle == ProjAIStyleID.Explosive)) return;
        int core = -1, shard = -1;
        float bestCore = float.MaxValue, bestShard = float.MaxValue;
        var center = projectile.Center;
        bool free = false;
        int type = ModContent.ItemType<Singularity>();
        for (int i = 0; i < Main.maxItems; i++)
        {
            var item = Main.item[i];
            if (!item.active) { free = true; continue; }
            if (item.type != type && item.type != ItemID.DarkShard) continue;
            if (item.IsAir || item.beingGrabbed || item.shimmered) continue;
            // Keep larger native areas. Only the crafting search gets a minimum radius.
            float distance = Vector2.DistanceSquared(center, item.Center);
            if (distance > CraftRadius * CraftRadius && !projectile.Hitbox.Intersects(item.Hitbox)) continue;
            if (Main.netMode == NetmodeID.Server && item.playerIndexTheItemIsReservedFor != Main.maxPlayers &&
                item.playerIndexTheItemIsReservedFor != projectile.owner) continue;
            if (item.type == type && distance < bestCore) { core = i; bestCore = distance; }
            if (item.type == ItemID.DarkShard && distance < bestShard) { shard = i; bestShard = distance; }
            if (bestCore == 0 && bestShard == 0 && free) break;
        }
        if (core < 0 || shard < 0 || !free) return;

        var result = new Item(ModContent.ItemType<EntangledSingularity>(),2);
        ((EntangledSingularity)result.ModItem).Pair = Guid.NewGuid();
        int slot = Item.NewItem(projectile.GetSource_FromThis(), Main.item[core].Hitbox, result, noBroadcast:true);
        if ((uint)slot >= Main.maxItems) return;
        Consume(core);
        Consume(shard);
        Sync(slot);
    }

    private static void Consume(int index)
    {
        Item item = Main.item[index];
        if (--item.stack <= 0) item.TurnToAir();
        Sync(index);
    }
    private static void Sync(int index)
    {
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncItem, number:index);
    }
}
