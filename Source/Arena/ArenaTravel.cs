using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using MonoMod.Cil;
using SubworldLibrary;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AEBeyondDimensions;

// Stored in world saves. Keep existing values stable.
internal enum ArenaBiome : byte
{
    Natural, Hallow, Corruption, Crimson, Jungle, Snow, Desert, Mushroom, Underworld, Dungeon, Modded
}

[ExtendsFromMod("SubworldLibrary")]
[JITWhenModsEnabled("SubworldLibrary")]
public sealed class ArenaTravel : ModSystem
{
    internal const int MinSpacing = 4;
    internal const int MaxSpacing = 256;
    internal const int DefaultSpacing = 32;
    internal static int PlatformItem { get; private set; }
    internal static int BuiltItem { get; set; }
    internal static int BuiltSpacing { get; set; }
    internal static int Spacing { get; private set; } = DefaultSpacing;
    internal static bool Day { get; private set; } = true;
    private static int biomeCode;
    internal static ArenaBiome Biome => biomeCode < (int)ArenaBiome.Modded
        ? (ArenaBiome)biomeCode : ArenaBiome.Modded;
    internal static ModBiome SelectedModBiome { get; private set; }
    internal static ModBiome SelectedSubregion { get; private set; }
    internal static string ModBiomeName => SelectedModBiome?.FullName ?? string.Empty;
    internal static bool Configured { get; private set; }
    // Keep the old signed spacing compatible with 0.1.44 saves. The sign selects
    // night, bits 0..8 are the interval, and higher bits select the biome.
    private const int BiomeShift = 9;
    private const int SpacingMask = (1 << BiomeShift) - 1;
    internal static int Settings => Configured ? Encode(Spacing, biomeCode, Day) : 0;

    private static int Encode(int spacing, int code, bool day) =>
        (spacing | (code << BiomeShift)) * (day ? 1 : -1);

    private static bool Valid(int value) =>
        value != int.MinValue &&
        (Math.Abs(value) & SpacingMask) is >= MinSpacing and <= MaxSpacing &&
        (Math.Abs(value) >> BiomeShift) < (int)ArenaBiome.Modded + ArenaModBiomes.All.Count;

    private static void SelectBiome(int code)
    {
        biomeCode = code;
        SelectedModBiome = code < (int)ArenaBiome.Modded
            ? null : ArenaModBiomes.All[code - (int)ArenaBiome.Modded];
        SelectedSubregion = ArenaModBiomes.SubregionFor(ModBiomeName);
    }

    private static void ReadSettings(int value)
    {
        Configured = Valid(value);
        Spacing = Configured ? Math.Abs(value) & SpacingMask : DefaultSpacing;
        Day = !Configured || value > 0;
        SelectBiome(Configured ? Math.Abs(value) >> BiomeShift : (int)ArenaBiome.Natural);
    }

    internal static void ImportLayout(int mainSettings, int item)
    {
        if (!Valid(mainSettings)) return;
        PlatformItem = ArenaPlatforms.Valid(item) ? item : 0;
        // Existing arenas own their biome and time. A new arena also inherits
        // the time if the player set it in the old main-world setup dialog.
        if (Configured && BuiltSpacing > 0) Spacing = Math.Abs(mainSettings) & SpacingMask;
        else ReadSettings(mainSettings);
    }

    public override void ClearWorld()
    {
        ReadSettings(0);
        BuiltSpacing = PlatformItem = BuiltItem = 0;
        ArenaPlatforms.Clear();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        // Session indices are never persisted. Missing mods fall back to Natural,
        // preserving time, platform spacing and structures in the same world.
        if (Configured) tag["settings"] = Biome == ArenaBiome.Modded
            ? Encode(Spacing, (int)ArenaBiome.Natural, Day) : Settings;
        if (SelectedModBiome != null) tag["modBiome"] = ModBiomeName;
        if (PlatformItem != 0) tag["platform"] = ItemID.Search.GetName(PlatformItem);
        if (BuiltSpacing > 0)
        {
            tag["builtSpacing"] = BuiltSpacing;
            if (BuiltItem != 0) tag["builtPlatform"] = ItemID.Search.GetName(BuiltItem);
            ArenaPlatforms.Save(tag);
        }
    }

    public override void LoadWorldData(TagCompound tag)
    {
        ReadSettings(tag.GetInt("settings"));
        BuiltSpacing = tag.GetInt("builtSpacing");
        PlatformItem = ArenaPlatforms.Resolve(tag.GetString("platform"));
        string built = tag.GetString("builtPlatform");
        BuiltItem = ArenaPlatforms.Resolve(built);
        if (built.Length > 0 && BuiltItem == 0) BuiltItem = -1;
        if (BuiltSpacing > 0) ArenaPlatforms.Restore(tag);
        if (Configured && BuiltSpacing > 0 && ArenaModBiomes.TryCode(tag.GetString("modBiome"), out int code))
            SelectBiome(code);
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(ArenaPlatforms.Pack(Settings, PlatformItem));
        ArenaPlatforms.Send(writer);
    }

    public override void NetReceive(BinaryReader reader)
    {
        long layout = reader.ReadInt64();
        ReadSettings((int)layout);
        PlatformItem = (int)(layout >> 32);
        BuiltSpacing = ArenaPlatforms.Receive(reader) ? Spacing : 0;
    }

    public override void Load()
    {
        // Vanilla derives these two zones from height and walls after scanning
        // nearby tiles. Apply the arena's choice just before mod biomes are read.
        MonoModHooks.Add(typeof(BiomeLoader).GetMethod(nameof(BiomeLoader.UpdateBiomes), [typeof(Player)])!,
            UpdateArenaDepth);
        IL_Main.UpdateTime_SpawnTownNPCs += SkipMissingDungeonEntrance;
    }

    internal static bool MissingEntrance =>
        !WorldGen.InWorld(Main.dungeonX, Main.dungeonY, 8) && SubworldSystem.IsActive<ArenaWorld>();

    public override void PostUpdateEverything() => ArenaPlatforms.Illuminate();

    public override void PostSetupRecipes() => ArenaPlatforms.Collect();

    public override void PostSetupContent()
    {
        // Calamity also tries to spawn the Old Man independently every night tick.
        if (!ModLoader.TryGetMod("CalamityMod", out var calamity)) return;
        var spawn = calamity.Code.GetType("CalamityMod.Systems.WorldMiscUpdateSystem")?.GetMethod(
            "TrySpawnOldMan", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, Type.EmptyTypes, null);
        if (spawn?.ReturnType == typeof(void))
            MonoModHooks.Add(spawn, (Action<Action>)(orig => { if (!MissingEntrance) orig(); }));
    }

    private void SkipMissingDungeonEntrance(ILContext il)
    {
        // A platform arena has no dungeon entrance. Spawning the Old Man at
        // (0, 0) makes his nighttime furniture search run outside the map.
        // Skip just his spawn branch without changing any world progress.
        var cursor = new ILCursor(il);
        if (!cursor.TryGotoNext(MoveType.Before,
            i => i.MatchLdsfld(typeof(NPC), nameof(NPC.downedBoss3)),
            i => i.MatchBrtrue(out _), i => i.MatchLdloc(out _), i => i.MatchBrtrue(out _),
            i => i.MatchCall(typeof(NPC), "GetSpawnSourceForTownSpawn"),
            i => i.MatchLdsfld(typeof(Main), nameof(Main.dungeonX))))
        {
            Mod.Logger.Warn("Could not locate the dungeon entrance NPC spawn check.");
            return;
        }
        cursor.Index++;
        cursor.EmitDelegate<Func<bool, bool>>(defeated => defeated || MissingEntrance);
    }

    internal static bool HasDepthOverride =>
        Biome is ArenaBiome.Underworld or ArenaBiome.Dungeon && SubworldSystem.IsActive<ArenaWorld>();

    private static void UpdateArenaDepth(Action<BiomeLoader, Player> orig, BiomeLoader loader, Player player)
    {
        if (HasDepthOverride)
        {
            player.ZoneSkyHeight = player.ZoneOverworldHeight = player.ZoneDirtLayerHeight = false;
            player.ZoneBeach = player.ZoneRain = player.ZoneSandstorm = false;
            player.ZoneDungeon = player.ZoneRockLayerHeight = Biome == ArenaBiome.Dungeon;
            player.ZoneUnderworldHeight = Biome == ArenaBiome.Underworld;
        }
        orig(loader, player);
    }

    public override void TileCountsAvailable(ReadOnlySpan<int> tileCounts)
    {
        if (Biome is ArenaBiome.Natural or ArenaBiome.Modded || !SubworldSystem.IsActive<ArenaWorld>()) return;
        // Use vanilla scene metrics so background, player biome flags and summon
        // checks agree. Natural mode leaves the next scan completely untouched.
        var scene = Main.SceneMetrics;
        scene.HolyTileCount = Biome == ArenaBiome.Hallow ? SceneMetrics.HallowTileMax : 0;
        scene.EvilTileCount = Biome == ArenaBiome.Corruption ? SceneMetrics.CorruptionTileMax : 0;
        scene.BloodTileCount = Biome == ArenaBiome.Crimson ? SceneMetrics.CrimsonTileMax : 0;
        scene.JungleTileCount = Biome == ArenaBiome.Jungle ? SceneMetrics.JungleTileMax : 0;
        scene.SnowTileCount = Biome == ArenaBiome.Snow ? SceneMetrics.SnowTileMax : 0;
        scene.SandTileCount = Biome == ArenaBiome.Desert ? SceneMetrics.DesertTileThreshold : 0;
        scene.MushroomTileCount = Biome == ArenaBiome.Mushroom ? SceneMetrics.MushroomTileMax : 0;
    }

    internal static bool CanReach(Player player, int x, int y) =>
        player.active && !player.dead && WorldGen.InWorld(x, y, 1) &&
        Main.tile[x, y].HasTile && Main.tile[x, y].TileType == ModContent.TileType<ArenaTeleporterTile>() &&
        player.IsInTileInteractionRange(x, y, TileReachCheckSettings.Simple);

    internal static void Use(int x, int y)
    {
        if (Main.dedServ || !CanReach(Main.LocalPlayer, x, y) || !Main.mouseItem.IsAir) return;
        if (SubworldSystem.IsActive<ArenaWorld>())
        {
            ArenaPanel.ShowEnvironment(x, y);
            return;
        }
        if (SubworldSystem.AnyActive())
        {
            Main.NewText(Language.GetTextValue("Mods.AEBeyondDimensions.Arena.MainOnly"));
            return;
        }
        if (!Configured || Terraria.UI.ItemSlot.ShiftInUse)
            ArenaPanel.Show(x, y, Spacing, !Configured);
        else
            Apply(x, y, Spacing, true, Settings, PlatformItem, PlatformItem);
    }

    internal static void Exit(int x, int y)
    {
        if (SubworldSystem.IsActive<ArenaWorld>() && CanReach(Main.LocalPlayer, x, y) && Main.mouseItem.IsAir)
            SubworldSystem.Exit();
    }

    internal static void Apply(int x, int y, int spacing, bool enter, int initialSettings, int item, int previous)
    {
        if (spacing is < MinSpacing or > MaxSpacing || !ArenaPlatforms.Valid(item) || SubworldSystem.AnyActive()) return;
        Submit(x, y, Encode(spacing, (int)ArenaBiome.Natural, Day), enter, initialSettings, item, previous);
    }

    internal static void ApplyEnvironment(int x, int y, ArenaBiome biome, bool day, int initialSettings)
    {
        if (!SubworldSystem.IsActive<ArenaWorld>() || biome > ArenaBiome.Dungeon) return;
        Submit(x, y, Encode(Spacing, (int)biome, day), false, initialSettings, PlatformItem, PlatformItem);
    }

    internal static void ApplyModEnvironment(int x, int y, string fullName, bool day, int initialSettings)
    {
        if (!SubworldSystem.IsActive<ArenaWorld>() || !ArenaModBiomes.TryCode(fullName, out int code)) return;
        Submit(x, y, Encode(Spacing, code, day), false, initialSettings, PlatformItem, PlatformItem);
    }

    private static void Submit(int x, int y, int requested, bool enter, int initialSettings, int item, int previous)
    {
        if (!CanReach(Main.LocalPlayer, x, y) || !Main.mouseItem.IsAir) return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            var packet = TeamNetwork.Packet(TeamOp.Arena, initialSettings);
            packet.Write((short)x);
            packet.Write((short)y);
            packet.Write(requested);
            packet.Write(enter);
            packet.Write(item);
            packet.Write(previous);
            packet.Send();
            return;
        }
        PlatformItem = item;
        ReadSettings(requested);
        if (SubworldSystem.IsActive<ArenaWorld>()) ArenaWorld.SetTime();
        if (enter)
        {
            var player = Main.LocalPlayer;
            player.GetModPlayer<ArenaReturn>().Remember(player.Bottom);
            SubworldSystem.Enter<ArenaWorld>();
        }
        else Main.NewText(Language.GetTextValue(SubworldSystem.IsActive<ArenaWorld>()
            ? "Mods.AEBeyondDimensions.Arena.Applied" : "Mods.AEBeyondDimensions.Arena.Saved"));
    }

    internal static void Receive(BinaryReader reader, int who, int expected)
    {
        if (Main.netMode != NetmodeID.Server || (uint)who >= Main.maxPlayers ||
            reader.BaseStream.Length - reader.BaseStream.Position < 17) return;
        int x = reader.ReadInt16(), y = reader.ReadInt16();
        int requested = reader.ReadInt32();
        bool enter = reader.ReadBoolean();
        int item = reader.ReadInt32(), previous = reader.ReadInt32();
        if (!ArenaPlatforms.Valid(item)) return;
        if (!Valid(requested) || !CanReach(Main.player[who], x, y)) return;
        bool arena = SubworldSystem.IsActive<ArenaWorld>();
        if (arena)
        {
            if (enter || item != PlatformItem || (Math.Abs(requested) & SpacingMask) != Spacing) return;
        }
        else if (SubworldSystem.AnyActive() || Math.Abs(requested) > MaxSpacing || (requested > 0) != Day)
            return;

        if ((expected != Settings || previous != PlatformItem) && (requested != Settings || item != PlatformItem))
        {
            NetMessage.SendData(MessageID.WorldData, who);
            Terraria.Chat.ChatHelper.SendChatMessageToClient(
                NetworkText.FromKey("Mods.AEBeyondDimensions.Arena.Changed"), Color.Orange, who);
            return;
        }
        if (Settings != requested || item != PlatformItem)
        {
            PlatformItem = item;
            ReadSettings(requested);
            if (arena) ArenaWorld.SetTime();
            NetMessage.SendData(MessageID.WorldData);
        }
        if (enter) SubworldSystem.MovePlayerToSubworld<ArenaWorld>(who);
        else Terraria.Chat.ChatHelper.SendChatMessageToClient(
            NetworkText.FromKey(arena ? "Mods.AEBeyondDimensions.Arena.Applied"
                : "Mods.AEBeyondDimensions.Arena.Saved"), Color.White, who);
    }
}

[ExtendsFromMod("SubworldLibrary")]
[JITWhenModsEnabled("SubworldLibrary")]
public sealed class ArenaReturn : ModPlayer
{
    private Guid world;
    private Vector2 bottom;

    internal void Remember(Vector2 position)
    {
        world = Main.ActiveWorldFileData.UniqueId;
        bottom = position;
    }

    public override void OnEnterWorld()
    {
        if (world == Guid.Empty || SubworldSystem.AnyActive()) return;
        bool sameWorld = world == Main.ActiveWorldFileData.UniqueId;
        world = Guid.Empty;
        if (!sameWorld || Main.netMode != NetmodeID.SinglePlayer) return;
        Vector2 position = bottom - new Vector2(Player.width / 2f, Player.height);
        if (Collision.SolidCollision(position, Player.width, Player.height) ||
            Collision.LavaCollision(position, Player.width, Player.height)) return;
        Player.Bottom = bottom;
        Player.velocity = Vector2.Zero;
        Player.fallStart = (int)(Player.position.Y / 16);
    }
}
