using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using ScriptureMod.Common.Players;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Steps and draws the finale after the Human Self falls: white flash, black screen, "Your chaos is released".</summary>
    public class ChaosFinale : ModSystem
    {
        public override void PostUpdateEverything()
        {
            if (Main.netMode == NetmodeID.Server) return;
            Main.LocalPlayer.GetModPlayer<ScribePlayer>().StepFinale();
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            // last, so it covers everything, the inventory and the death screen included
            layers.Add(new LegacyGameInterfaceLayer("ScriptureMod: Chaos Finale", () =>
            {
                Draw();
                return true;
            }, InterfaceScaleType.None));
        }

        private static void Draw()
        {
            ScribePlayer p = Main.LocalPlayer.GetModPlayer<ScribePlayer>();
            if (p.FinaleTick < 0) return;

            Rectangle screen = new Rectangle(0, 0, Main.screenWidth, Main.screenHeight);
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            if (p.BlackAlpha > 0f) Main.spriteBatch.Draw(pixel, screen, Color.Black * p.BlackAlpha);
            if (p.FlashAlpha > 0f) Main.spriteBatch.Draw(pixel, screen, Color.White * p.FlashAlpha);

            if (p.TextAlpha > 0f)
            {
                Color color = Main.hslToRgb(Main.GlobalTimeWrappedHourly * 0.5f % 1f, 1f, 0.65f) * p.TextAlpha;
                Vector2 middle = new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
                if (p.Group)
                {
                    Utils.DrawBorderStringBig(Main.spriteBatch, "YOUR GROUP'S CHAOS", middle - new Vector2(0f, 30f), color, 1.1f, 0.5f, 0.5f);
                    Utils.DrawBorderStringBig(Main.spriteBatch, "HAS BEEN RELEASED", middle + new Vector2(0f, 30f), color, 1.1f, 0.5f, 0.5f);
                }
                else
                    Utils.DrawBorderStringBig(Main.spriteBatch, "YOUR CHAOS IS RELEASED", middle, color, 1.1f, 0.5f, 0.5f);
            }
        }
    }
}
