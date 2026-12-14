using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.DataStructures;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
public sealed class ArenaPlatforms : GlobalTile
{
    internal static readonly List<int> Choices = new();
    private static byte[] mask;
    private static int Bytes => (Main.maxTilesX * Main.maxTilesY + 7) / 8;
    internal static long Pack(int settings, int item) => ((long)item << 32) | (uint)settings;
    internal static void Clear() => mask = null;
    public override void Unload() { Clear(); Choices.Clear(); }

    internal static bool Valid(int item) => item == 0 || Choices.Contains(item);
    internal static int Resolve(string key) =>
        !string.IsNullOrEmpty(key) && ItemID.Search.TryGetId(key, out int id) && Valid(id) ? id : 0;

    internal static void Collect()
    {
        Choices.Clear();
        Choices.Add(0);
        var seen = new HashSet<(int, int)>();
        for (int id = 1; id < ItemLoader.ItemCount; id++)
        {
            if (!ContentSamples.ItemsByType.TryGetValue(id, out Item item)) continue;
            int tile = item.createTile, style = item.placeStyle;
            if (tile < 0 || tile >= TileLoader.TileCount || !TileID.Sets.Platforms[tile] ||
                style < 0 || style > 1800 || item.ModItem?.Mod.Side is ModSide.Client or ModSide.Server) continue;
            // Standard platforms use 27 horizontal frames per style, one row per material.
            if (tile != TileID.Platforms)
            {
                var data = TileObjectData.GetTileData(tile, style);
                if (data == null || data.Width != 1 || data.Height != 1 ||
                    data.CoordinateFullHeight != 18 || data.CoordinateFullWidth != 18 ||
                    (style != 0 && (!data.StyleHorizontal || data.StyleMultiplier != 27 || data.StyleWrapLimit != 27)))
                    continue;
            }
            if (seen.Add((tile, style))) Choices.Add(id);
        }
    }

    private static bool Owned(int x, int y)
    {
        if (mask == null || (uint)x >= Main.maxTilesX || (uint)y >= Main.maxTilesY) return false;
        int n = y * Main.maxTilesX + x;
        return n / 8 < mask.Length && (mask[n / 8] & (1 << (n % 8))) != 0;
    }

    private static void Mark(int x, int y, bool owned)
    {
        int n = y * Main.maxTilesX + x;
        int bit = 1 << (n % 8);
        mask[n / 8] = (byte)(owned ? mask[n / 8] | bit : mask[n / 8] & ~bit);
    }

    internal static void Send(BinaryWriter writer)
    {
        if (mask == null) { writer.Write(0); return; }
        using var buffer = new MemoryStream();
        using (var zip = new DeflateStream(buffer, CompressionLevel.Fastest, true)) zip.Write(mask);
        writer.Write((int)buffer.Length);
        writer.Write(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    internal static bool Receive(BinaryReader reader)
    {
        int size = reader.ReadInt32();
        if (size == 0) { Clear(); return false; }
        using var zip = new DeflateStream(new MemoryStream(reader.ReadBytes(size)), CompressionMode.Decompress);
        mask = new byte[Bytes];
        zip.ReadExactly(mask);
        return true;
    }

    public override void DrawEffects(int i, int j, int type, SpriteBatch batch, ref TileDrawInfo info)
    {
        if (!Owned(i,j) || !TileID.Sets.Platforms[type] || Main.tile[i,j].IsTileInvisible) return;
        info.tileLight = Color.White;
    }

    internal static void Illuminate()
    {
        if (mask == null || Main.dedServ || Main.gameMenu) return;
        int left = Math.Max(0, (int)(Main.screenPosition.X / 16) - 16);
        int top = Math.Max(0, (int)(Main.screenPosition.Y / 16) - 16);
        int right = Math.Min(Main.maxTilesX, left + Main.screenWidth / 16 + 34);
        int bottom = Math.Min(Main.maxTilesY, top + Main.screenHeight / 16 + 34);
        for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x += 2)
            {
                if (!Owned(x,y)) continue;
                Tile tile = Main.tile[x,y];
                if (tile.HasTile && TileID.Sets.Platforms[tile.TileType] && !tile.IsTileInvisible)
                    Lighting.AddLight(x, y, 1.05f, 1.09f, 1.14f);
            }
    }

    internal static void Save(TagCompound tag)
    {
        if (mask != null) tag["generatedPlatforms"] = mask;
    }

    internal static void Restore(TagCompound tag)
    {
        mask = tag.GetByteArray("generatedPlatforms");
        if (mask.Length == Bytes) return;
        // Only the exclusive AE tile can safely be inferred in a pre-0.1.48 world.
        mask = new byte[Bytes];
        int old = ModContent.TileType<ArenaPlatformTile>();
        for (int y = 42; y < Main.maxTilesY - 42; y++)
            for (int x = 39; x < Main.maxTilesX - 39; x++)
                if (Main.tile[x,y].HasTile && Main.tile[x,y].TileType == old) Mark(x,y,true);
    }

    internal static void Arrange(int spacing, int spawn)
    {
        mask ??= new byte[Bytes];
        int id = ArenaTravel.PlatformItem;
        var item = id == 0 ? null : ContentSamples.ItemsByType[id];
        ushort type = (ushort)(item?.createTile ?? ModContent.TileType<ArenaPlatformTile>());
        short frame = (short)((item?.placeStyle ?? 0) * 18);
        bool support(int x, int y) => Main.tile[x,y].HasTile && !Owned(x,y);
        bool resize = ArenaTravel.BuiltSpacing != spacing;
        for (int y = 42; y < Main.maxTilesY - 42; y++)
        {
            bool row = (y - spawn) % spacing == 0;
            if (!row && ArenaTravel.BuiltSpacing == 0) continue;
            for (int x = 39; x < Main.maxTilesX - 39; x++)
            {
                Tile t = Main.tile[x,y];
                bool own = Owned(x,y);
                if (t.HasTile && !own) continue;
                if (own && t.HasTile && !TileID.Sets.Platforms[t.TileType] &&
                    TileLoader.GetTile(t.TileType)?.Name != "UnloadedTile")
                {
                    Mark(x,y,false);
                    continue;
                }
                if (!row && (!own || !t.HasTile || !(support(x,y-1) || support(x,y+1))))
                {
                    if (own) { t.ClearTile(); Mark(x,y,false); }
                    continue;
                }
                if (!resize && !t.HasTile) continue;
                t.HasTile = true;
                t.TileType = type;
                t.TileFrameX = 0;
                t.TileFrameY = frame;
                Mark(x,y,true);
            }
        }
    }

    private static bool Pad(int i, int j) => j == Main.spawnTileY && ArenaTeleporterTile.IsReturnPad(i,j-1);
    public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged) => !Pad(i,j);
    public override bool CanReplace(int i, int j, int type, int replacement) => !Owned(i,j) && !Pad(i,j);
    public override bool CanExplode(int i, int j, int type) => !Owned(i,j) && !Pad(i,j);
    public override bool Slope(int i, int j, int type) => !Owned(i,j) && !Pad(i,j);
    public override bool CanDrop(int i, int j, int type) => !Owned(i,j);
    public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (!Owned(i,j) || fail || effectOnly) return;
        noItem = true;
        Mark(i,j,false);
    }
    public override void PlaceInWorld(int i, int j, int type, Item item)
    {
        if (Owned(i,j)) Mark(i,j,false);
    }
}
