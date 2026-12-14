using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
[Autoload(Side = ModSide.Client)]
public sealed class ArenaDepthBackground : ModSystem
{
    private Asset<Texture2D> dungeon;

    public override void Load()
    {
        dungeon = Mod.Assets.Request<Texture2D>("Assets/Controller/Dungeon");
        On_Main.DrawUnderworldBackground += DrawDepth;
    }

    private void DrawDepth(On_Main.orig_DrawUnderworldBackground draw, Main game, bool flat)
    {
        if (Main.gameMenu || flat || !Main.BackgroundEnabled || !ArenaTravel.HasDepthOverride)
        {
            draw(game, flat);
            return;
        }

        int w = Main.screenWidth, h = Main.screenHeight;
        float offset = Main.screenPosition.Y + h / 2f - Main.spawnTileY * 16;
        if (ArenaTravel.Biome == ArenaBiome.Underworld)
        {
            // Let the game's own background renderer handle the animated layers.
            // Only this draw call sees the virtual depth. Gameplay keeps real coordinates.
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(0, 0, w, h), new Color(35, 10, 13));
            Vector2 camera = Main.screenPosition;
            try
            {
                Main.screenPosition.Y = (Main.UnderworldLayer + 90) * 16 - h / 2f +
                    Math.Clamp(offset * .15f, -480, 480);
                draw(game, false);
            }
            finally
            {
                Main.screenPosition = camera;
            }
            return;
        }

        var texture = dungeon.Value;
        int height = Math.Max(h + 80, texture.Height * 2);
        int width = (int)MathF.Round(texture.Width * (float)height / texture.Height);
        int top = (h - height) / 2 - (int)Math.Clamp(offset * .08f, -40, 40);
        int left = -(int)(Main.screenPosition.X * .12f) % width;
        for (int x = left; x < w; x += width)
            Main.spriteBatch.Draw(texture, new Rectangle(x, top, width, height), Color.White);
    }

    public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
    {
        if (!ArenaTravel.HasDepthOverride) return;
        tileColor = ArenaTravel.Biome == ArenaBiome.Underworld
            ? new Color(255, 190, 154) : new Color(174, 194, 233);
    }
}
