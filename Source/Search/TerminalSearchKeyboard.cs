using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ReLogic.Localization.IME;
using ReLogic.OS;
using Terraria;

namespace AEBeyondDimensions;

internal static class TerminalSearchKeyboard
{
    internal static bool Focused { get; set; }
    private static bool editingText;
    private static Rectangle? anchor;
    internal static bool WasComposing { get; set; }

    internal static bool IsComposing
    {
        get
        {
            var ime = Platform.Get<IImeService>();
            return editingText || ime.IsCandidateListVisible || !string.IsNullOrEmpty(ime.CompositionString);
        }
    }

    internal static void Load() => TextInputEXT.TextEditing += OnEditing;
    internal static void Unload()
    {
        TextInputEXT.TextEditing -= OnEditing;
        EndIme();
    }

    private static void OnEditing(string text, int start, int length)
    {
        if (!Focused) return;
        WasComposing |= editingText;
        editingText = !string.IsNullOrEmpty(text);
    }

    internal static void AnchorIme(int x, Rectangle field)
    {
        var transform = Main.UIScaleMatrix;
        var top = Vector2.Transform(new Vector2(x,field.Top), transform);
        var bottom = Vector2.Transform(new Vector2(x,field.Bottom), transform);
        var window = Main.instance.Window.ClientBounds;
        float sx = window.Width / (float)Math.Max(1, Main.screenWidth);
        float sy = window.Height / (float)Math.Max(1, Main.screenHeight);
        var rect = new Rectangle((int)(top.X * sx), (int)(top.Y * sy), 1, Math.Max(1, (int)((bottom.Y - top.Y) * sy)));
        if (anchor == rect) return;
        TextInputEXT.SetInputRectangle(rect);
        anchor = rect;
    }

    internal static void EndIme()
    {
        SearchInputMode.OnBlur();
        if (anchor.HasValue) TextInputEXT.SetInputRectangle(Rectangle.Empty);
        anchor = null;
        WasComposing = editingText = false;
    }

    internal static string ReadText(string current) =>
        Main.GetInputText(current).Replace("\t", "").Replace('＠', '@').Replace('＃', '#');
}
