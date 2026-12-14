using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

public sealed partial class ArenaPanel
{
    private const int PageSize = 6;
    private readonly List<ModBiome> matches = new();
    private readonly Dictionary<ModBiome, Asset<Texture2D>> icons = new();
    private Mod[] sources = Array.Empty<Mod>();
    private int modFilter, modPage;
    private bool modTab, searchFocused, escapeHeld;
    private string modBiomeName = "", search = "", lastSearch = "";

    private Texture2D BiomeIcon(ModBiome entry)
    {
        if (!icons.TryGetValue(entry, out var icon))
        {
            // Biomes may omit their bestiary art. The label is always selectable.
            string path = entry.BestiaryIcon;
            if (!string.IsNullOrWhiteSpace(path) && path.Contains('/'))
                ModContent.RequestIfExists(path, out icon, AssetRequestMode.AsyncLoad);
            icons.Add(entry, icon);
        }
        return icon?.IsLoaded == true ? icon.Value : null;
    }

    private bool SelectionOnPage()
    {
        int start = modPage * PageSize;
        for (int i = start; i < Math.Min(matches.Count, start + PageSize); i++)
            if (matches[i].FullName == modBiomeName) return true;
        return false;
    }

    private void OpenBiomeBrowser()
    {
        modBiomeName = ArenaTravel.ModBiomeName;
        modTab = biome == ArenaBiome.Modded && ArenaModBiomes.All.Count > 0;
        search = "";
        modFilter = 0;
        sources = ArenaModBiomes.All.Select(entry => entry.Mod).Distinct().ToArray();
        RefreshBiomes();
        if (modTab)
            modPage = Math.Max(0, matches.FindIndex(entry => entry.FullName == modBiomeName)) / PageSize;
    }

    private void RefreshBiomes()
    {
        matches.Clear();
        modPage = 0;
        lastSearch = search;
        // Ignore word separators so that e.g. "Sunken Sea" also finds "SunkenSeaBiome".
        static string Compact(string value) => new(value.Where(char.IsLetterOrDigit).ToArray());
        string query = Compact(search);
        bool Matches(string value) => Compact(value).Contains(query, StringComparison.OrdinalIgnoreCase);
        foreach (var entry in ArenaModBiomes.All)
        {
            if (modFilter > 0 && entry.Mod != sources[modFilter - 1]) continue;
            if (query.Length == 0 || Matches(entry.DisplayName.Value) || Matches(entry.FullName) ||
                Matches(entry.Mod.DisplayNameClean))
                matches.Add(entry);
        }
    }

    private void BlurSearch()
    {
        if (!searchFocused) return;
        searchFocused = false;
        TerminalSearchKeyboard.Focused = false;
        TerminalSearchKeyboard.EndIme();
    }

    private void UpdateSearch(bool click, Point mouse, Rectangle field)
    {
        if (click && !field.Contains(mouse)) BlurSearch();
        if (click && field.Contains(mouse) && !searchFocused)
        {
            Main.clrInput();
            searchFocused = true;
            TerminalSearchKeyboard.Focused = true;
        }
        if (!searchFocused || !Main.hasFocus) return;
        PlayerInput.WritingText = true;
        Main.instance.HandleIME();
        int caret = (int)(TerminalFont.Measure(search).X * .79f * field.Height / 34f);
        TerminalSearchKeyboard.AnchorIme(Math.Min(field.Right - 8, field.Left + 8 + caret), field);
        bool composing = TerminalSearchKeyboard.IsComposing || TerminalSearchKeyboard.WasComposing;
        string next = TerminalSearchKeyboard.ReadText(search).Replace("\r", "").Replace("\n", "");
        search = next.Length > 64 ? next[..64] : next;
        if (!composing && Main.inputTextEnter) BlurSearch();
        TerminalSearchKeyboard.WasComposing = false;
    }
}
