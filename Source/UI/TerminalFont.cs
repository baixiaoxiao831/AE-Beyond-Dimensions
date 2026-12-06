using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

internal static class TerminalFont
{
    // Noto Sans SC, rasterized at 24 px/em with a 24 px ascent and 5 px descent.
    private const float Unit = 27f / 29f;
    private readonly record struct Glyph(byte Page, Rectangle Area, short Left, short Top, float Advance);
    private static Dictionary<int, Glyph>? glyphs;
    private static readonly Dictionary<byte, Asset<Texture2D>> pages = new();

    private static readonly Dictionary<int,Glyph> optical = new();
    private static readonly Dictionary<byte,Asset<Texture2D>> opticalPages = new();
    private static readonly int[] sizes = {12,14,16,18,20,22,24,26,28,30,32,36,40,44,48,56};

    private static int Strike(float pixels)
    {
        if (pixels < 11 || pixels > 59) return 0;
        int i = Array.BinarySearch(sizes, (int)MathF.Floor(pixels));
        if (i < 0) i = Math.Max(0, ~i - 1);
        if (i + 1 < sizes.Length && pixels - sizes[i] > sizes[i+1] - pixels) i++;
        return sizes[i];
    }

    internal static void LoadMetrics()
    {
        if (glyphs != null) return;
        Dictionary<int, Glyph> metrics;
        {
            using var stream = ModContent.GetInstance<ProbeMod>().GetFileStream("Data/TerminalGlyphs.bin");
            using var reader = new BinaryReader(stream);
            int count = reader.ReadInt32();
            metrics = new Dictionary<int, Glyph>(count);
            for (int i = 0; i < count; i++)
            {
                int code = reader.ReadInt32();
                byte page = reader.ReadByte();
                var area = new Rectangle(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadByte(), reader.ReadByte());
                metrics.Add(code, new(page, area, reader.ReadInt16(), reader.ReadInt16(), reader.ReadUInt16() / 64f));
            }
        }
        using var extra = new BinaryReader(ModContent.GetInstance<ProbeMod>().GetFileStream("Data/TerminalOptical.bin"));
        int strikes = extra.ReadInt32();
        for (int i = 0; i < strikes; i++)
        {
            int key = extra.ReadInt32();
            byte page = extra.ReadByte();
            var area = new Rectangle(extra.ReadUInt16(), extra.ReadUInt16(), extra.ReadByte(), extra.ReadByte());
            optical[key] = new(page, area, extra.ReadInt16(), extra.ReadInt16(), 0);
        }
        glyphs = metrics;
    }

    internal static void Unload() { glyphs = null; pages.Clear(); optical.Clear(); opticalPages.Clear(); }

    private static bool MeasureGlyphs(string text, out Vector2 size)
    {
        LoadMetrics();
        float x = 0, width = 0;
        int lines = 1;
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value == '\r') continue;
            if (rune.Value == '\n') { width = Math.Max(width, x); x = 0; lines++; continue; }
            if (!glyphs!.TryGetValue(rune.Value, out var g)) { size = default; return false; }
            x += g.Advance;
        }
        size = new Vector2(Math.Max(width, x), lines * 29);
        return true;
    }

    internal static Vector2 Measure(string text, float scale = 1)
    {
        if (MeasureGlyphs(text, out var size)) return size * (Unit * scale);
        var font = FontAssets.MouseText.Value;
        return font.MeasureString(text) * (27f * scale / font.LineSpacing);
    }

    internal static void Draw(SpriteBatch batch, string text, Vector2 at, Color color,
        float scale = 1, float anchorX = 0, float anchorY = 0)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (!MeasureGlyphs(text, out var size))
        {
            var font = FontAssets.MouseText.Value;
            batch.DrawString(font, text, at, color, 0, font.MeasureString(text) * new Vector2(anchorX, anchorY),
                27f * scale / font.LineSpacing, SpriteEffects.None, 0);
            return;
        }
        float factor = Unit * scale;
        at -= size * new Vector2(anchorX, anchorY) * factor;
        // Snap the glyph origin after UI scaling. Snapping UI coordinates before the
        // transform leaves fractional screen pixels at common scales such as 125%.
        var matrix = Main.UIScaleMatrix;
        float zoom = Math.Max(.01f, matrix.M11);
        int strike = Strike(24 * factor * zoom);
        float x = 0, baseline = 24;
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value == '\r') continue;
            if (rune.Value == '\n') { baseline += 29; x = 0; continue; }
            var g = glyphs![rune.Value];
            if (g.Area.Width > 0 && g.Area.Height > 0)
            {
                var ink = g;
                bool native = strike != 0 && optical.TryGetValue(rune.Value * 64 + strike, out ink);
                if (!native) ink = g;
                var cache = native ? opticalPages : pages;
                if (!cache.TryGetValue(ink.Page, out var page))
                    cache[ink.Page] = page = ModContent.GetInstance<ProbeMod>().Assets.Request<Texture2D>(
                        $"Assets/TerminalFont/{(native ? "Optical" : "Page")}{ink.Page}", AssetRequestMode.ImmediateLoad);
                float inkScale = native ? 1f / zoom : factor;
                var pen = at + new Vector2(x, baseline) * factor + new Vector2(ink.Left, ink.Top) * inkScale;
                pen.X = (MathF.Round(pen.X * zoom + matrix.M41) - matrix.M41) / zoom;
                pen.Y = (MathF.Round(pen.Y * zoom + matrix.M42) - matrix.M42) / zoom;
                batch.Draw(page.Value, pen, ink.Area, color, 0, Vector2.Zero, inkScale, SpriteEffects.None, 0);
            }
            x += g.Advance;
        }
    }

    internal static void Count(SpriteBatch batch, string text, Vector2 position, float width, float maxScale = .7f)
    {
        var font = FontAssets.MouseText.Value;
        var measured = font.MeasureString(text);
        float baseScale = 20f / font.LineSpacing;
        float scale = Math.Min(maxScale, width / Math.Max(1, measured.X * baseScale));
        batch.DrawString(font, text, position, Color.White, 0, measured,
            baseScale * scale, SpriteEffects.None, 0);
    }
}
