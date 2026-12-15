using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Biomes
{
    /// <summary>
    /// Three-layer parallax sky. Textures are Backgrounds/{Prefix}Far, Mid and Close.
    /// Vanilla places surface backgrounds relative to the world's ground level, which pushes them off the
    /// bottom of the screen up in Heaven, so all three layers are drawn here, relative to the city instead.
    /// </summary>
    public abstract class HeavenBackground : ModSurfaceBackgroundStyle
    {
        protected abstract string Prefix { get; }
        protected abstract bool Capital { get; }

        public override void ModifyFarFades(float[] fades, float transitionSpeed)
        {
            for (int i = 0; i < fades.Length; i++)
            {
                fades[i] += i == Slot ? transitionSpeed : -transitionSpeed;
                if (fades[i] > 1f) fades[i] = 1f;
                if (fades[i] < 0f) fades[i] = 0f;
            }
        }

        // returning false stops the game drawing its own close layer (far and mid default to none)
        public override bool PreDrawCloseBackground(SpriteBatch spriteBatch)
        {
            float opacity = Main.bgAlphaFarBackLayer[Slot];
            if (Main.gameMenu || opacity <= 0f)
                return false;

            // follows day and night, but never gets as dark as the ground does
            Color color = Color.Lerp(Main.ColorOfTheSkies, Color.White, 0.25f) * opacity;

            //    layer    ground row, screen height, sideways, up/down
            Draw(spriteBatch, color, "Far",   470, 0.60f, 0.03f, 0.02f);
            Draw(spriteBatch, color, "Mid",   488, 0.78f, 0.08f, 0.05f);
            Draw(spriteBatch, color, "Close", 524, 0.93f, 0.16f, 0.09f);
            return false;
        }

        /// <summary>The nearest city of this style, or null if there is none.</summary>
        private SkyCityInfo NearestCity(Vector2 position)
        {
            SkyCityInfo best = null;
            float bestDistance = float.MaxValue;
            foreach (var c in ScriptureWorldSystem.Cities)
            {
                if (c.Capital != Capital)
                    continue;
                float distance = Vector2.DistanceSquared(position, new Vector2(c.X, c.Y) * 16f);
                if (distance < bestDistance) { best = c; bestDistance = distance; }
            }
            return best;
        }

        private void Draw(SpriteBatch spriteBatch, Color color, string layer,
            int groundRow, float screenHeight, float parallaxX, float parallaxY)
        {
            Texture2D texture = ModContent.Request<Texture2D>(
                "ScriptureMod/Backgrounds/" + Prefix + layer, AssetRequestMode.ImmediateLoad).Value;

            Vector2 camera = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f;
            SkyCityInfo city = NearestCity(camera);
            float cityX = city != null ? city.X * 16f : 0f;
            float cityY = city != null ? city.Y * 16f : camera.Y;

            float scale = Math.Max(1f, Main.screenHeight / 750f);
            int width = (int)(texture.Width * scale);
            int height = (int)(texture.Height * scale);

            // clamped, so the skyline can never leave the screen however high or low you go
            float shift = MathHelper.Clamp((cityY - camera.Y) * parallaxY, -40f, 90f) * scale;
            int y = (int)(Main.screenHeight * screenHeight - groundRow * scale + shift);

            // the middle of the texture (the cathedral) lines up with the middle of the city
            float x = Main.screenWidth / 2f + (cityX - camera.X) * parallaxX - width / 2f;
            x %= width;
            if (x > 0) x -= width;

            for (; x < Main.screenWidth; x += width)
                spriteBatch.Draw(texture, new Rectangle((int)x, y, width, height), color);

            // carry the cloud bank on to the bottom of tall screens
            if (y + height < Main.screenHeight)
            {
                Color cloud = Capital ? new Color(255, 243, 210) : new Color(238, 244, 255);
                if (layer == "Far") cloud = Capital ? new Color(251, 227, 164) : new Color(178, 200, 238);
                if (layer == "Mid") cloud = Capital ? new Color(255, 233, 174) : new Color(211, 225, 250);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                    new Rectangle(0, y + height, Main.screenWidth, Main.screenHeight - y - height),
                    new Rectangle(0, 0, 1, 1), cloud.MultiplyRGBA(color));
            }
        }
    }

    public class ZionBackground : HeavenBackground
    {
        protected override string Prefix => "Zion";
        protected override bool Capital => true;
    }

    public class SkyCityBackground : HeavenBackground
    {
        protected override string Prefix => "SkyCity";
        protected override bool Capital => false;
    }

    /// <summary>Backdrop for the City of Hell, which sits underground as far as the game is concerned.</summary>
    public class HellCityBackground : ModUndergroundBackgroundStyle
    {
        public override void FillTextureArray(int[] textureSlots)
        {
            int edge = BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/HellCityEdge");
            int fill = BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/HellCityFill");
            textureSlots[0] = edge;
            textureSlots[1] = fill;
            textureSlots[2] = edge;
            textureSlots[3] = fill;
        }
    }
}
