using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Biomes
{
    /// <summary>
    /// Tinted sky and three parallax layers, placed by screen height so they stay in view
    /// all the way up the falling cities and the rift.
    /// </summary>
    public abstract class BreachSkyBackground : ModSurfaceBackgroundStyle
    {
        protected abstract string Prefix { get; }
        protected abstract Color Tint { get; }
        protected abstract Color[] Fill { get; }     // carries far, mid and close down to the screen's edge

        public override void ModifyFarFades(float[] fades, float transitionSpeed)
        {
            for (int i = 0; i < fades.Length; i++)
                fades[i] = MathHelper.Clamp(fades[i] + (i == Slot ? transitionSpeed : -transitionSpeed), 0f, 1f);
        }

        public override bool PreDrawCloseBackground(SpriteBatch spriteBatch)
        {
            float opacity = Main.bgAlphaFarBackLayer[Slot];
            if (Main.gameMenu || opacity <= 0f)
                return false;

            Color light = Color.Lerp(Main.ColorOfTheSkies, Color.White, 0.3f) * opacity;
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight),
                new Rectangle(0, 0, 1, 1), Tint * opacity);

            Draw(spriteBatch, light, 0, "Far", 472, 0.62f, 0.03f);
            Draw(spriteBatch, light, 1, "Mid", 496, 0.78f, 0.08f);
            Draw(spriteBatch, light, 2, "Close", 528, 0.94f, 0.16f);
            return false;
        }

        private void Draw(SpriteBatch spriteBatch, Color color, int layer, string name,
            int groundRow, float screenHeight, float parallax)
        {
            Texture2D texture = ModContent.Request<Texture2D>(
                "ScriptureMod/Backgrounds/" + Prefix + name, AssetRequestMode.ImmediateLoad).Value;

            float scale = Math.Max(1f, Main.screenHeight / 750f);
            int width = (int)(texture.Width * scale), height = (int)(texture.Height * scale);
            float camera = Main.screenPosition.Y + Main.screenHeight / 2f;
            float shift = MathHelper.Clamp(((float)Main.worldSurface * 16f - camera) * parallax * 0.1f, -30f, 70f) * scale;
            int y = (int)(Main.screenHeight * screenHeight - groundRow * scale + shift);

            float x = -(Main.screenPosition.X * parallax) % width;
            if (x > 0) x -= width;
            for (; x < Main.screenWidth; x += width)
                spriteBatch.Draw(texture, new Rectangle((int)x, y, width, height), color);

            if (y + height < Main.screenHeight)
                spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                    new Rectangle(0, y + height, Main.screenWidth, Main.screenHeight - y - height),
                    new Rectangle(0, 0, 1, 1), Fill[layer].MultiplyRGBA(color));
        }
    }

    public class FallenBackground : BreachSkyBackground
    {
        protected override string Prefix => "Fallen";
        protected override Color Tint => new Color(150, 145, 170) * 0.7f;
        protected override Color[] Fill => new[] { new Color(184, 173, 150), new Color(184, 173, 150), new Color(184, 173, 150) };
    }

    public class BreachBackground : BreachSkyBackground
    {
        protected override string Prefix => "Breach";
        protected override Color Tint => new Color(60, 8, 8) * 0.9f;
        protected override Color[] Fill => new[] { new Color(90, 20, 14), new Color(42, 10, 14), new Color(22, 5, 10) };
    }

    public abstract class BreachDepths : ModUndergroundBackgroundStyle
    {
        protected abstract string Prefix { get; }

        public override void FillTextureArray(int[] textureSlots)
        {
            int edge = BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/" + Prefix + "Edge");
            int fill = BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/" + Prefix + "Fill");
            textureSlots[0] = edge;
            textureSlots[1] = fill;
            textureSlots[2] = edge;
            textureSlots[3] = fill;
        }
    }

    public class FallenUnderground : BreachDepths { protected override string Prefix => "Fallen"; }
    public class BreachUnderground : BreachDepths { protected override string Prefix => "Breach"; }
}
