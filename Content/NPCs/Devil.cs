using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.NPCs
{
    /// <summary>A devil with ruined wings who prowls Hell on foot and in the air, wrapped in a dark red aura.</summary>
    public class Devil : Wanderer
    {
        protected override Point PickAir()
        {
            int x = (int)(NPC.Center.X / 16f) + Main.rand.Next(-30, 31);
            int y = (int)(NPC.Center.Y / 16f) + Main.rand.Next(-20, 15);
            x = Math.Clamp(x, 50, Main.maxTilesX - 50);
            y = Math.Clamp(y, ScriptureWorldSystem.UnderworldTop + 20, Main.maxTilesY - 60);
            return new Point(x * 16, y * 16);
        }

        protected override bool TryPickGround(out Point spot)
        {
            int x = (int)(NPC.Center.X / 16f) + Main.rand.Next(-25, 26);
            int y = (int)(NPC.Center.Y / 16f);
            int top = Math.Max(y - 8, ScriptureWorldSystem.UnderworldTop + 20);
            return FindFloor(x, top, Math.Min(y + 40, Main.maxTilesY - 45), out spot);
        }

        public override void AI()
        {
            base.AI();
            if (Main.netMode == NetmodeID.Server) return;

            Lighting.AddLight(NPC.Center, 0.55f, 0.05f, 0.12f);
            if (Main.rand.NextBool(4))
            {
                int type = Main.rand.NextBool(3) ? DustID.Torch : DustID.Shadowflame;
                Dust dust = Dust.NewDustDirect(NPC.position - new Vector2(8f, 4f), NPC.width + 16, NPC.height, type);
                dust.noGravity = true;
                dust.velocity = new Vector2(dust.velocity.X * 0.2f, -1f);
            }
        }

        // the aura, drawn behind the body
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D aura = ModContent.Request<Texture2D>("ScriptureMod/Content/NPCs/DevilAura",
                AssetRequestMode.ImmediateLoad).Value;
            float pulse = (float)Math.Sin((Main.GameUpdateCount + NPC.whoAmI * 20) / 18.0);
            spriteBatch.Draw(aura, NPC.Center - screenPos, null, Color.White * (0.75f + 0.15f * pulse),
                0f, aura.Size() / 2f, 1.7f + 0.15f * pulse, SpriteEffects.None, 0f);
            return true;
        }
    }
}
