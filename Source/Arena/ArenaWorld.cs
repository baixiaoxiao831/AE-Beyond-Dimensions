using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.WorldBuilding;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
[JITWhenModsEnabled("SubworldLibrary")]
public sealed class ArenaWorld : Subworld
{
    private const string SettingsKey = "!AEBeyondDimensions.Arena";
    private const int SpawnRow = 300;

    public override int Width => 4200;
    public override int Height => 1200;
    public override bool ShouldSave => true;
    public override List<GenPass> Tasks => [new PassLegacy(DisplayName.Value, Generate)];

    // Subworld Library copies this before clearing the current world's mod systems.
    public override void CopyMainWorldData() =>
        SubworldSystem.CopyWorldData(SettingsKey, ArenaPlatforms.Pack(ArenaTravel.Settings, ArenaTravel.PlatformItem));

    public override void ReadCopiedMainWorldData()
    {
        if (SubworldSystem.Current == this)
        {
            long layout = SubworldSystem.ReadCopiedWorldData<long>(SettingsKey);
            ArenaTravel.ImportLayout((int)layout, (int)(layout >> 32));
        }
    }

    public override void OnEnter() => ReturnPendingItems();
    public override void OnExit() => ReturnPendingItems();

    private static void ReturnPendingItems()
    {
        if (Main.netMode != NetmodeID.SinglePlayer) return;
        // Refund against the departing world's bank before the library saves the player.
        Main.LocalPlayer.GetModPlayer<TerminalBench>().Refund();
        Main.LocalPlayer.GetModPlayer<TerminalReforgePlayer>().ReturnInput();
    }

    private static void Generate(GenerationProgress progress, GameConfiguration config)
    {
        Main.spawnTileX = Main.maxTilesX / 2;
        Main.spawnTileY = SpawnRow;
        Main.worldSurface = 400;
        Main.rockLayer = 600;
        ArrangePlatforms();
        int pad = ModContent.TileType<ArenaTeleporterTile>();
        WorldGen.PlaceTile(Main.spawnTileX + 4, SpawnRow - 1, pad, mute: true, forced: true);
        progress.Set(1);
    }

    public override void OnLoad()
    {
        SubworldSystem.hideUnderworld = false;
        // Older arenas may have saved an Old Man with an out-of-bounds home.
        if (Main.netMode != NetmodeID.MultiplayerClient && ArenaTravel.MissingEntrance)
            foreach (NPC npc in Main.ActiveNPCs)
                if (npc.type == NPCID.OldMan && !WorldGen.InWorld(npc.homeTileX, npc.homeTileY, 8))
                    npc.active = false;
        if (Main.netMode != NetmodeID.MultiplayerClient && (ArenaTravel.BuiltSpacing != ArenaTravel.Spacing ||
            ArenaTravel.BuiltItem != ArenaTravel.PlatformItem))
            ArrangePlatforms();
        SetTime();
    }

    public override void Update()
    {
        SetTime();
        // Subworld Library skips the vanilla world tick in this arena.
        // Let Terraria queue flow, interactions and synchronization as usual.
        if (Main.netMode != NetmodeID.MultiplayerClient && ++Liquid.skipCount > 1)
        {
            Liquid.UpdateLiquid();
            Liquid.skipCount = 0;
        }
    }

    internal static void SetTime()
    {
        Main.dayTime = ArenaTravel.Day;
        Main.time = Main.dayTime ? 27000 : 16200;
    }

    private static void ArrangePlatforms()
    {
        int spacing = ArenaTravel.Spacing;
        ArenaPlatforms.Arrange(spacing, SpawnRow);
        ArenaTravel.BuiltSpacing = spacing;
        ArenaTravel.BuiltItem = ArenaTravel.PlatformItem;
    }
}

[ExtendsFromMod("SubworldLibrary")]
public sealed class ArenaPlatformTile : ModTile
{
    public override string Texture => "AEBeyondDimensions/Assets/Controller/ArenaPlatform";

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = Main.tileSolidTop[Type] = Main.tileSolid[Type] = true;
        Main.tileNoAttach[Type] = Main.tileTable[Type] = Main.tileLighted[Type] = true;
        TileID.Sets.Platforms[Type] = TileID.Sets.DisableSmartCursor[Type] = true;
        AddMapEntry(new Color(85, 147, 170), CreateMapEntryName());
        AdjTiles = [TileID.Platforms];
        TileObjectData.newTile.CoordinateHeights = [16];
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.newTile.StyleMultiplier = TileObjectData.newTile.StyleWrapLimit = 27;
        TileObjectData.newTile.UsesCustomCanPlace = false;
        TileObjectData.addTile(Type);
    }

    public override void PostSetDefaults() => Main.tileNoSunLight[Type] = false;
    public override bool CanDrop(int i, int j) => false;
    public override bool CanKillTile(int i, int j, ref bool blockDamaged) =>
        !ArenaTeleporterTile.IsReturnPad(i, j - 1);
    public override bool CanExplode(int i, int j) => false;
    public override bool Slope(int i, int j) => false;
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = .18f;
        g = .32f;
        b = .39f;
    }
}
