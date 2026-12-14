using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using SubworldLibrary;
using Terraria;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
[JITWhenModsEnabled("SubworldLibrary")]
public sealed class ArenaModBiomes : ModSystem
{
    // Only content shared by server and client can be an arena-wide choice.
    // Sort by stable internal name, independent of display language and load order.
    internal static IReadOnlyList<ModBiome> All { get; private set; } = Array.Empty<ModBiome>();
    private static readonly Dictionary<string, int> Codes = new(StringComparer.Ordinal);
    private static bool installed;

    internal static bool TryCode(string fullName, out int code) =>
        Codes.TryGetValue(fullName ?? string.Empty, out code);

    internal static ModBiome SubregionFor(string fullName)
    {
        // Calamity 2.2.4 checks its six subregions for ZoneSunkenSea. The
        // standalone SunkenSeaBiome flag only controls the broader scene.
        if (fullName == "CalamityMod/SunkenSeaBiome" &&
            TryCode("CalamityMod/TimelessShoresBiome", out int shores))
            return All[shores - (int)ArenaBiome.Modded];
        return null;
    }

    public override void PostSetupContent()
    {
        var entries = ModContent.GetContent<ModBiome>()
            .Where(b => b.Mod.Side == ModSide.Both &&
                b.GetType().GetMethod(nameof(ModBiome.IsBiomeActive), [typeof(Player)])?.DeclaringType != typeof(ModBiome))
            .OrderBy(b => b.FullName, StringComparer.Ordinal)
            .ToArray();
        if (entries.Length == 0) return;

        MonoModHooks.Modify(typeof(BiomeLoader).GetMethod(nameof(BiomeLoader.UpdateBiomes), [typeof(Player)])!,
            ExtendBiomeTest);
        if (!installed)
        {
            Mod.Logger.Warn("Arena biome simulation unavailable on this version of tModLoader.");
            return;
        }
        All = entries;
        for (int i = 0; i < entries.Length; i++)
            Codes.Add(entries[i].FullName, (int)ArenaBiome.Modded + i);
    }

    private static void ExtendBiomeTest(ILContext il)
    {
        var cursor = new ILCursor(il);
        installed = cursor.TryGotoNext(MoveType.Before,
            i => i.MatchLdarg(1),
            i => i.MatchCallvirt<ModBiome>(nameof(ModBiome.IsBiomeActive)));
        if (!installed) return;
        // Keep the receiver across the original IsBiomeActive(player) call. Merge
        // before tML stores its flags so enter/leave, visuals and sync run normally.
        cursor.Emit(OpCodes.Dup);
        cursor.Index += 2;
        cursor.EmitDelegate<Func<ModBiome, bool, bool>>(IncludeSelectedBiome);
    }

    private static bool IncludeSelectedBiome(ModBiome entry, bool active) =>
        active || ((ReferenceEquals(entry, ArenaTravel.SelectedModBiome) ||
            ReferenceEquals(entry, ArenaTravel.SelectedSubregion)) && SubworldSystem.IsActive<ArenaWorld>());

    public override void Unload()
    {
        installed = false;
        All = Array.Empty<ModBiome>();
        Codes.Clear();
    }
}
