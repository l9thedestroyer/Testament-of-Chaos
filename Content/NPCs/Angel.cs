using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.NPCs
{
    /// <summary>
    /// An angel who walks and flies around a sky city, sometimes visits another,
    /// and now and then says something odd as you walk past. ai[0] = which city it belongs to.
    /// </summary>
    public class Angel : Wanderer
    {
        private static readonly string[] Quirks =
        {
            "Be not afraid. I'm mostly here for the view.",
            "My halo is a little crooked today, isn't it?",
            "I counted the clouds. Then one moved.",
            "Harp practice went... loudly.",
            "Do you ever just flap for no reason?",
            "I'm moulting. Please don't look.",
            "Lovely day. They're all lovely. It's a lot.",
            "You walk? On purpose? How brave.",
            "I left my trumpet somewhere. Again.",
            "Someone keeps sitting on the soft cloud.",
            "Peace be with you. And snacks, if you have any.",
            "I tried to use stairs once.",
            "Is it still Tuesday? We don't do nights properly.",
            "The choir says I'm 'enthusiastic'.",
            "Mind the edge. You're the one without wings.",
            "I polished every bell. Ask me how my ears are.",
            "Feathers everywhere. Every single day.",
            "A Harpy called me a show-off.",
            "I was told to glow less.",
            "Blessings! That one was free."
        };

        private string line = "";

        private int HomeCity { get => (int)NPC.ai[0]; set => NPC.ai[0] = value; }
        private ref float Talking => ref NPC.localAI[1];
        private ref float Quiet => ref NPC.localAI[2];
        private bool playerWasNear;

        protected override bool Lingering => Talking > 0f;     // stops to chat

        public override void AI()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient &&
                (HomeCity < 0 || HomeCity >= ScriptureWorldSystem.Cities.Count))
            {
                NPC.active = false;
                return;
            }

            base.AI();

            if (Main.netMode != NetmodeID.Server)
                Chatter();
        }

        protected override Point PickAir()
        {
            // now and then, set off for a neighbouring island
            if (Main.rand.NextBool(12))
            {
                int other = AngelSystem.NeighbourOf(HomeCity);
                if (other >= 0) HomeCity = other;
            }
            return AngelSystem.SpotAround(ScriptureWorldSystem.Cities[HomeCity]);
        }

        protected override bool TryPickGround(out Point spot)
        {
            SkyCityInfo c = ScriptureWorldSystem.Cities[HomeCity];
            int x = c.X + Main.rand.Next(-c.HalfW + 2, c.HalfW - 1);
            // from street height (indoors too) or from high up (rooftops)
            int top = c.Y - (Main.rand.NextBool() ? 4 : 40);
            return FindFloor(x, top, c.Y + 4, out spot);
        }

        private void Chatter()
        {
            Player player = Main.LocalPlayer;
            bool near = !player.dead && System.Math.Abs(player.Center.X - NPC.Center.X) < 110f
                                     && System.Math.Abs(player.Center.Y - NPC.Center.Y) < 130f;
            if (Talking > 0) Talking--;
            if (Quiet > 0) Quiet--;

            // only as you come past, and only some of the time
            if (near && !playerWasNear && Quiet <= 0f && Main.rand.NextBool(2))
            {
                line = Main.rand.Next(Quirks);
                Talking = 240;
                Quiet = 900;
            }
            playerWasNear = near;
        }

        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Talking <= 0f || line.Length == 0) return;
            Utils.DrawBorderString(spriteBatch, line, NPC.Top - screenPos + new Vector2(0f, -18f),
                new Color(255, 240, 180), 0.9f, 0.5f, 0.5f);
        }
    }
}
