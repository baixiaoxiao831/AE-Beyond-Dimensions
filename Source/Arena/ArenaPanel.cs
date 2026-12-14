using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
[Autoload(Side = ModSide.Client)]
public sealed partial class ArenaPanel : ModSystem
{
    private const int MinSpacing = ArenaTravel.MinSpacing, MaxSpacing = ArenaTravel.MaxSpacing;
    private int platformIndex, platformPage, initialPlatform;
    private int tileX, tileY, spacing, initialSettings;
    private static readonly (ArenaBiome Biome, int Icon)[] Biomes =
    {
        (ArenaBiome.Natural, ItemID.GrassSeeds),
        (ArenaBiome.Hallow, ItemID.CrystalShard),
        (ArenaBiome.Corruption, ItemID.RottenChunk),
        (ArenaBiome.Crimson, ItemID.Vertebrae),
        (ArenaBiome.Jungle, ItemID.JungleSpores),
        (ArenaBiome.Snow, ItemID.SnowBlock),
        (ArenaBiome.Desert, ItemID.SandBlock),
        (ArenaBiome.Mushroom, ItemID.GlowingMushroom),
        (ArenaBiome.Underworld, ItemID.Hellstone),
        (ArenaBiome.Dungeon, ItemID.GoldenKey)
    };
    private ArenaBiome biome;
    private bool day, environment, firstSetup, open, waitForRelease;
    private bool leftDown, pressed, dragging;
    private long lastNumberClick;
    private bool editingSpacing;
    private string number = "";

    private void EndNumber(bool commit)
    {
        if (commit && editingSpacing && int.TryParse(number,out int value))
            spacing = Math.Clamp(value, MinSpacing, MaxSpacing);
        editingSpacing = false;
        lastNumberClick = 0;
    }

    private void UpdateNumber(bool click, bool inside)
    {
        if (click && !inside) EndNumber(true);
        if (click && inside && !editingSpacing)
        {
            long now = Environment.TickCount64;
            if (lastNumberClick != 0 && now-lastNumberClick <= 400)
            {
                Main.clrInput();
                editingSpacing = true;
                number = "";
                lastNumberClick = 0;
            }
            else lastNumberClick = now;
        }
        if (!editingSpacing) return;
        PlayerInput.WritingText = true;
        string text = Main.GetInputText(number);
        number = "";
        foreach (char c in text)
            if (c is >= '0' and <= '9' && number.Length < 3) number += c;
        if (Main.inputTextEnter) EndNumber(true);
    }

    internal static void Show(int x, int y, int spacing, bool firstSetup)
    {
        if (Main.dedServ || Main.gameMenu) return;
        var panel = Open(x, y);
        panel.environment = false;
        panel.initialPlatform = ArenaTravel.PlatformItem;
        panel.platformIndex = Math.Max(0, ArenaPlatforms.Choices.IndexOf(panel.initialPlatform));
        panel.platformPage = panel.platformIndex / 30;
        panel.spacing = Math.Clamp(spacing, MinSpacing, MaxSpacing);
        panel.firstSetup = firstSetup;
    }

    internal static void ShowEnvironment(int x, int y)
    {
        if (Main.dedServ || Main.gameMenu) return;
        var panel = Open(x, y);
        panel.environment = true;
        panel.biome = ArenaTravel.Biome;
        panel.day = ArenaTravel.Day;
        panel.OpenBiomeBrowser();
    }

    private static ArenaPanel Open(int x, int y)
    {
        var panel = ModContent.GetInstance<ArenaPanel>();
        panel.BlurSearch();
        panel.EndNumber(false);
        panel.escapeHeld = false;
        panel.initialSettings = ArenaTravel.Settings;
        panel.tileX = x;
        panel.tileY = y;
        panel.waitForRelease = false;
        panel.leftDown = Main.mouseLeft;
        panel.pressed = panel.dragging = false;
        panel.open = true;
        Main.LocalPlayer.mouseInterface = true;
        Main.mouseRightRelease = false;
        return panel;
    }

    private void Close()
    {
        BlurSearch();
        EndNumber(false);
        open = pressed = dragging = false;
        waitForRelease = true;
    }

    public override void OnWorldUnload()
    {
        BlurSearch();
        EndNumber(false);
        open = waitForRelease = false;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!open) return;
        var terminal = ModContent.GetInstance<TerminalSystem>();
        if (Main.gameMenu || Main.LocalPlayer.dead || Main.mapFullscreen || Main.ingameOptionsWindow ||
            Main.drawingPlayerChat || Main.hideUI || terminal.CapturesMovement || terminal.BrowserOwnsInput ||
            !ArenaTravel.CanReach(Main.LocalPlayer, tileX, tileY))
        {
            Close();
            return;
        }
        Main.LocalPlayer.mouseInterface = true;
        PlayerInput.LockVanillaMouseScroll("AEBeyondDimensions: Arena");
        if (!Main.hasFocus) { BlurSearch(); EndNumber(false); }
        if (searchFocused || editingSpacing) PlayerInput.WritingText = true;
    }

    public override void PostUpdateInput()
    {
        if ((!open && !waitForRelease) || Main.gameMenu) return;
        var current = PlayerInput.Triggers.Current;
        bool escape = Keyboard.GetState().IsKeyDown(Keys.Escape);
        bool cancel = escape || (current.Inventory && !searchFocused && !editingSpacing);
        if (!open && !Main.mouseLeft && !Main.mouseRight && !cancel)
        {
            waitForRelease = false;
            return;
        }

        // Capture before the inventory and the held item see the press, including the
        // portion of a click that remains held after a button closes the dialog.
        pressed |= open && Main.hasFocus && Main.mouseLeft && !leftDown;
        leftDown = Main.mouseLeft;
        Main.mouseLeft = Main.mouseRight = false;
        current.MouseLeft = current.MouseRight = current.Inventory = false;
        if (escape && !escapeHeld && editingSpacing) EndNumber(false);
        else if (escape && !escapeHeld && searchFocused)
        {
            if (!TerminalSearchKeyboard.IsComposing) BlurSearch();
        }
        else if (cancel && !escapeHeld) Close();
        escapeHeld = escape;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (!open) return;
        int cursor = layers.FindIndex(layer => layer.Name == "Vanilla: Cursor");
        layers.Insert(cursor < 0 ? layers.Count : cursor, new LegacyGameInterfaceLayer(
            "AEBeyondDimensions: Arena", Draw, InterfaceScaleType.UI));
    }

    private static string Text(string key) => Language.GetTextValue("Mods.AEBeyondDimensions.Arena." + key);

    private bool Draw()
    {
        var batch = Main.spriteBatch;
        TerminalSkin.BeginPixelBatch(batch);
        var viewport = batch.GraphicsDevice.Viewport;
        var size = Vector2.Transform(new Vector2(viewport.Width, viewport.Height), Matrix.Invert(Main.UIScaleMatrix));
        const int columns = 5;
        int width = environment ? columns * 113 - 8 + 36 : 480;
        bool hasTabs = environment && ArenaModBiomes.All.Count > 0;
        int height = hasTabs ? 440 : environment ? 312 : 452;
        float scale = Math.Min(Math.Clamp(size.Y / 760, 1, 1.3f),
            Math.Min((size.X - 12) / width, (size.Y - 12) / height));
        var origin = (size - new Vector2(width, height) * scale) / 2;
        Rectangle Box(int x, int y, int w, int h) => new(
            (int)MathF.Round(origin.X + x * scale), (int)MathF.Round(origin.Y + y * scale),
            (int)MathF.Round(w * scale), (int)MathF.Round(h * scale));
        var mouse = Main.MouseScreen.ToPoint();
        bool click = pressed && Main.hasFocus && !PlayerInput.IgnoreMouseInterface;
        pressed = false;
        void Fill(Rectangle rect, Color color) => batch.Draw(TextureAssets.MagicPixel.Value, rect, color);
        void Label(string text, Rectangle area, Color color, float anchor = 0, float font = .79f)
        {
            float fit = Math.Min(scale * font, (area.Width - 6) / Math.Max(1, TerminalFont.Measure(text).X));
            TerminalFont.Draw(batch, text, new Vector2(area.X + area.Width * anchor, area.Center.Y),
                color, fit, anchor, .5f);
        }
        int Px(int n) => Math.Max(1, (int)MathF.Round(n * scale));
        void SelectedButton(Rectangle bounds, bool hover)
        {
            // Draw a shallow inset face with a short indicator inside the face.
            // Keep the indicator independent of the stretching on normal buttons.
            int edge = Px(2), lip = Px(1);
            Fill(bounds, TerminalSkin.Ink);
            var face = bounds;
            face.Inflate(-edge, -edge);
            Fill(face, new Color(72, 119, 170));
            face.Y += edge;
            face.Height -= edge;
            Fill(face, new Color(230, 250, 255));
            face.Height -= lip;
            face.X += lip;
            face.Width -= lip * 2;
            Fill(face, hover ? new Color(197, 235, 255) : new Color(168, 218, 250));

            int half = Px(15);
            var bar = new Rectangle(bounds.Center.X - half, bounds.Bottom - Px(9), half * 2, Px(4));
            var ends = bar;
            ends.Inflate(0, -lip);
            bar.Inflate(-lip, 0);
            Fill(ends, new Color(28, 100, 181));
            Fill(bar, new Color(28, 100, 181));
            bar.Height -= lip;
            Fill(bar, new Color(21, 145, 232));
        }
        bool Button(Rectangle box, string text, bool enabled = true, bool? selected = null, int icon = 0)
        {
            bool hover = box.Contains(mouse);
            if (selected == true) SelectedButton(box, hover);
            else
            {
                string art = !enabled ? "ButtonDisabled" : hover ? "ButtonHighlighted" : "Button";
                TerminalSkin.Button(batch, Mod.Assets.Request<Texture2D>("Assets/Orders/" + art).Value, box);
            }
            var label = box;
            if (icon != 0)
            {
                Main.instance.LoadItem(icon);
                var texture = TextureAssets.Item[icon].Value;
                var frame = Main.itemAnimations[icon]?.GetFrame(texture) ??
                    new Rectangle(0, 0, texture.Width, texture.Height);
                float iconScale = Math.Min(scale, 22 * scale / Math.Max(frame.Width, frame.Height));
                batch.Draw(texture, new Vector2(box.Center.X, box.Y + Px(17)), frame, Color.White,
                    0, new Vector2(frame.Width, frame.Height) / 2, iconScale, SpriteEffects.None, 0);
                label.Y += Px(27);
                label.Height = Px(22);
            }
            else if (selected.HasValue) label.Y -= Px(3);
            Label(text, label, selected == true ? new Color(34, 60, 95)
                : enabled && hover ? TerminalSkin.Ink : Color.White, .5f);
            if (!enabled || !hover || !click) return false;
            TerminalSounds.PlayClick();
            return true;
        }

        void DrawModBiomes()
        {
            void ChangeFilter(int step)
            {
                int count = sources.Length + 1;
                modFilter = (modFilter + step + count) % count;
                RefreshBiomes();
            }
            if (Button(Box(18, 84, 36, 34), "<")) ChangeFilter(-1);
            if (Button(Box(256, 84, 36, 34), ">")) ChangeFilter(1);
            string source = modFilter == 0 ? Text("AllMods") : sources[modFilter - 1].DisplayNameClean;
            Label(source, Box(58, 84, 194, 34), TerminalSkin.Ink, .5f);

            var field = Box(301, 84, 232, 34);
            UpdateSearch(click, mouse, field);
            if (Button(Box(539, 84, 36, 34), "×", search.Length > 0)) search = "";
            if (search != lastSearch) RefreshBiomes();
            TerminalSkin.Inset(batch, field, TerminalSkin.Ink);
            bool placeholder = !searchFocused && search.Length == 0;
            string display = placeholder ? Text("SearchBiomes") : search;
            if (searchFocused)
            {
                display += ReLogic.OS.Platform.Get<ReLogic.Localization.IME.IImeService>().CompositionString;
                if (Main.GameUpdateCount % 60 < 30) display += "|";
                Fill(Box(306, 114, 222, 2), new Color(93, 204, 255));
            }
            Label(display, Box(309, 84, 216, 34), placeholder ? new Color(175, 189, 211) : Color.White);

            if (matches.Count == 0)
                Label(Text("NoBiomes"), Box(18, 126, 557, 162), TerminalSkin.Ink, .5f);
            for (int slot = 0; slot < PageSize; slot++)
            {
                int index = modPage * PageSize + slot;
                if (index >= matches.Count) break;
                ModBiome entry = matches[index];
                int x = 18 + slot % 2 * 283, y = 126 + slot / 2 * 56;
                var bounds = Box(x, y, 274, 50);
                bool selected = biome == ArenaBiome.Modded && modBiomeName == entry.FullName;
                bool active = Main.LocalPlayer.InModBiome(entry);
                bool hover = bounds.Contains(mouse);
                if (Button(bounds, "", selected: selected))
                {
                    biome = ArenaBiome.Modded;
                    modBiomeName = entry.FullName;
                }
                var icon = BiomeIcon(entry);
                int indent = icon == null ? 12 : 45;
                if (icon != null)
                {
                    float iconScale = Math.Min(1.5f * scale, 28 * scale / Math.Max(icon.Width, icon.Height));
                    batch.Draw(icon, Box(x + 9, y + 6, 28, 30).Center.ToVector2(), null, Color.White, 0,
                        icon.Size() / 2, iconScale, SpriteEffects.None, 0);
                }
                Color ink = selected || hover ? new Color(34, 60, 95) : Color.White;
                string name = entry.DisplayName.Value;
                Label(string.IsNullOrWhiteSpace(name) ? entry.Name : name,
                    Box(x + indent, y + 4, (active ? 201 : 265) - indent, 21), ink);
                if (active)
                {
                    TerminalSkin.Inset(batch, Box(x + 203, y + 6, 64, 18), new Color(28, 77, 86));
                    Label(Text("Active"), Box(x + 205, y + 6, 60, 18), new Color(153, 255, 227), .5f, .58f);
                }
                Label(hover ? entry.FullName : entry.Mod.DisplayNameClean,
                    Box(x + indent, y + 24, 265 - indent, 16), new Color(46, 58, 86), font: .56f);
            }

            int pages = Math.Max(1, (matches.Count + PageSize - 1) / PageSize);
            if (Button(Box(431, 293, 36, 32), "<", modPage > 0)) modPage--;
            if (Button(Box(539, 293, 36, 32), ">", modPage + 1 < pages)) modPage++;
            Label($"{modPage + 1} / {pages}", Box(470, 293, 66, 32), TerminalSkin.Ink, .5f, .68f);
            var subregion = biome == ArenaBiome.Modded && SelectionOnPage()
                ? ArenaModBiomes.SubregionFor(modBiomeName) : null;
            string hint = subregion == null ? Text("ModBiomeHint")
                : Language.GetTextValue("Mods.AEBeyondDimensions.Arena.Subregion", subregion.DisplayName.Value);
            Label(hint, Box(18, 293, 407, 32), TerminalSkin.Ink, font: .64f);
        }

        Fill(new Rectangle(0, 0, (int)Math.Ceiling(size.X), (int)Math.Ceiling(size.Y)), Color.Black * .53f);
        TerminalSkin.Panel(batch, Box(0, 0, width, height));
        string title = environment ? "Environment" : firstSetup ? "Setup" : "Title";
        Label(Text(title), Box(18, 8, 209, 32), TerminalSkin.Ink, font: .94f);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            Label(Text(environment ? "SharedEnvironment" : "Shared"), Box(232, 8, width - 250, 32), TerminalSkin.Ink, 1f, .62f);

        if (environment)
        {
            if (hasTabs)
            {
                if (Button(Box(18, 40, 274, 36), Text("VanillaTab"), selected: !modTab))
                {
                    BlurSearch();
                    modTab = false;
                }
                if (Button(Box(301, 40, 274, 36), Text("ModTab"), selected: modTab)) modTab = true;
            }
            if (hasTabs && modTab) DrawModBiomes();
            else
            {
                int top = hasTabs ? 104 : 40;
                Label(Text("Biome"), Box(18, top, 104, 26), TerminalSkin.Ink);
                if (biome is ArenaBiome.Underworld or ArenaBiome.Dungeon)
                    Label(Text(biome + "Hint"), Box(130, top, width - 148, 26), TerminalSkin.Ink, 1f, .68f);
                for (int i = 0; i < Biomes.Length; i++)
                {
                    var (choice, icon) = Biomes[i];
                    var bounds = Box(18 + i % columns * 113, top + 28 + i / columns * 66, 105, 60);
                    if (Button(bounds, Text(choice.ToString()), selected: biome == choice, icon: icon))
                        biome = choice;
                }
            }
            int timeY = height - 110, actionY = height - 56;
            Label(Text("Time"), Box(18, timeY, 263, 36), TerminalSkin.Ink);
            if (Button(Box(289, timeY, 139, 36), Text("Day"), selected: day)) day = true;
            if (Button(Box(436, timeY, 139, 36), Text("Night"), selected: !day)) day = false;

            if (Button(Box(18, actionY, 168, 38), Text("Cancel"))) Close();
            bool modded = biome == ArenaBiome.Modded;
            bool canApply = modTab ? modded && SelectionOnPage() : !modded;
            if (Button(Box(194, actionY, 169, 38), Text("Apply"), canApply))
            {
                Close();
                if (modded) ArenaTravel.ApplyModEnvironment(tileX, tileY, modBiomeName, day, initialSettings);
                else ArenaTravel.ApplyEnvironment(tileX, tileY, biome, day, initialSettings);
            }
            if (Button(Box(371, actionY, 204, 38), Text("Return")))
            {
                Close();
                ArenaTravel.Exit(tileX, tileY);
            }
            return true;
        }

        var quantity = Box(342, 156, 76, 36);
        UpdateNumber(click,quantity.Contains(mouse));
        Label(Text("Spacing"), Box(18, 156, 157, 36), TerminalSkin.Ink);
        if (Button(Box(176, 156, 36, 36), "-", spacing > MinSpacing)) spacing--;
        if (Button(Box(426, 156, 36, 36), "+", spacing < MaxSpacing)) spacing++;
        var track = Box(222, 156, 110, 36);
        if (click && Box(215, 156, 124, 36).Contains(mouse)) dragging = true;
        if (dragging && Main.hasFocus)
        {
            float fraction = Math.Clamp((mouse.X - track.Left) / (float)track.Width, 0, 1);
            spacing = MinSpacing + (int)MathF.Round(fraction * (MaxSpacing - MinSpacing));
        }
        if (!leftDown || !Main.hasFocus) dragging = false;
        TerminalSkin.Inset(batch, Box(222, 170, 110, 8), new Color(118, 125, 150));
        int handle = 222 + (int)MathF.Round(110f * (spacing - MinSpacing) / (MaxSpacing - MinSpacing));
        TerminalSkin.Panel(batch, Box(handle - 7, 160, 14, 28));
        TerminalSkin.Inset(batch, quantity, editingSpacing ? new Color(38,84,128) : TerminalSkin.Ink);
        Label(editingSpacing ? number+"|" : Language.GetTextValue("Mods.AEBeyondDimensions.Arena.Tiles", spacing), quantity, Color.White, .5f);

        TerminalSkin.Inset(batch, Box(18, 45, 444, 100), new Color(48, 55, 89));
        // Keep at least one neighboring platform visible above and below the center.
        int pitch = (int)MathF.Round(4 + 40 * MathF.Log(spacing / (float)MinSpacing, MaxSpacing / (float)MinSpacing));
        int rows = 44 / pitch;
        for (int row = -rows; row <= rows; row++)
        {
            int y = 95 + row * pitch;
            Fill(Box(25, y, 430, 3), TerminalSkin.Ink);
            Fill(Box(25, y, 430, 1), row == 0 ? new Color(96, 243, 248) : new Color(219, 222, 239));
        }

        var options = ArenaPlatforms.Choices;
        int pages = (options.Count + 29) / 30;
        if (Button(Box(318, 201, 34, 30), "<", platformPage > 0)) platformPage--;
        if (Button(Box(428, 201, 34, 30), ">", platformPage + 1 < pages)) platformPage++;
        Label($"{platformPage+1} / {pages}", Box(352,201,76,30), TerminalSkin.Ink,.5f,.68f);
        int hoverIndex = -1;
        for (int n = 0; n < 30; n++)
        {
            int index = platformPage * 30 + n;
            if (index >= options.Count) break;
            int id = options[index];
            var slot = Box(21 + 44 * (n % 10), 236 + 42 * (n / 10), 41, 40);
            if (slot.Contains(mouse)) hoverIndex = index;
            if (Button(slot, "", selected: index == platformIndex)) platformIndex = index;
            if (id != 0) Main.instance.LoadItem(id);
            var tex = id == 0 ? Mod.Assets.Request<Texture2D>("Assets/Controller/ArenaPlatformItem").Value : TextureAssets.Item[id].Value;
            var src = id == 0 ? tex.Bounds : Main.itemAnimations[id]?.GetFrame(tex) ?? tex.Bounds;
            float zoom = 24 * scale / Math.Max(src.Width,src.Height);
            batch.Draw(tex, new Vector2(slot.Center.X, slot.Center.Y - Px(3)), src, Color.White,
                0, src.Size() / 2, zoom, SpriteEffects.None, 0);
        }
        string Name(int index) => options[index] == 0 ? Text("DefaultPlatform") : Lang.GetItemNameValue(options[index]);
        Label(Text("Platform") + Name(platformIndex), Box(18,201,294,30), TerminalSkin.Ink);
        string hint = Text(editingSpacing || quantity.Contains(mouse) ? "EditSpacing" : "PlatformHint");
        if (hoverIndex >= 0)
        {
            int id = options[hoverIndex];
            string owner = id == 0 ? "AE" : ContentSamples.ItemsByType[id].ModItem?.Mod.DisplayNameClean ?? "Terraria";
            hint = Name(hoverIndex) + "  ·  " + owner;
        }
        Label(hint, Box(18,362,444,29), TerminalSkin.Ink,.5f,.68f);

        if (Button(Box(18, 396, 112, 38), Text("Cancel"))) Close();
        bool save = Button(Box(138, 396, 112, 38), Text("Save"));
        bool enter = Button(Box(258, 396, 204, 38), Text("Enter"));
        if (save || enter)
        {
            Close();
            ArenaTravel.Apply(tileX, tileY, spacing, enter, initialSettings, ArenaPlatforms.Choices[platformIndex], initialPlatform);
        }
        return true;
    }
}
