using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.NPCs
{
    /// <summary>
    /// A harmless, unkillable creature that walks about and flies.
    /// ai[0] is free for the subclass, ai[1] / ai[2] = where it is going, ai[3] = what it is doing.
    /// Its sheet has three looks, each with four flying frames followed by four walking frames.
    /// </summary>
    public abstract class Wanderer : ModNPC
    {
        private const float Flying = 0f, Landing = 1f, Walking = 2f;

        private ref float State => ref NPC.ai[3];
        private Vector2 Target => new(NPC.ai[1], NPC.ai[2]);
        private ref float Wait => ref NPC.localAI[0];
        private ref float Blocked => ref NPC.localAI[3];

        /// <summary>Somewhere in the air to fly to, in world pixels.</summary>
        protected abstract Point PickAir();

        /// <summary>Somewhere to land: the point the feet will touch, in world pixels.</summary>
        protected abstract bool TryPickGround(out Point spot);

        protected virtual bool Lingering => false;

        public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 24;

        public override void SetDefaults()
        {
            NPC.width = 20;
            NPC.height = 42;
            NPC.lifeMax = 250;
            NPC.damage = 0;
            NPC.friendly = true;                  // never attacks, and your weapons pass through
            NPC.dontTakeDamage = true;
            NPC.dontTakeDamageFromHostiles = true;
            NPC.lavaImmune = true;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.npcSlots = 0f;
            NPC.netAlways = true;
        }

        public override bool CheckActive() => false;    // the spawning systems decide when they leave

        public override void AI()
        {
            // on foot they obey gravity and walls; in the air they pass through buildings so they never get stuck
            // closed doors are the exception: they slip straight through, keeping level
            bool passingDoor = State == Walking && AtDoor();
            bool walking = State == Walking && !passingDoor;
            NPC.noGravity = !walking;
            NPC.noTileCollide = !walking;
            if (passingDoor) NPC.velocity.Y = 0f;

            if (Main.netMode != NetmodeID.MultiplayerClient)
                Decide();

            if (State == Walking) Walk();
            else Fly();

            if (Math.Abs(NPC.velocity.X) > 0.2f)
                NPC.direction = NPC.spriteDirection = NPC.velocity.X > 0 ? 1 : -1;
        }

        private void Fly()
        {
            bool landing = State == Landing;
            Vector2 to = Target - (landing ? NPC.Bottom : NPC.Center);
            float distance = to.Length();
            float speed = distance > 1200f ? 5f : 1.8f;          // hurry on long trips
            Vector2 wanted = distance > 8f ? to / distance * Math.Min(speed, 0.4f + distance / 40f) : Vector2.Zero;
            if (!landing)
                wanted.Y += (float)Math.Sin((Main.GameUpdateCount + NPC.whoAmI * 37) / 25.0) * 0.4f;
            if (Lingering) wanted *= 0.25f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, wanted, 0.06f);
        }

        private void Walk()
        {
            float dx = NPC.ai[1] - NPC.Center.X;
            float wanted = Lingering || Math.Abs(dx) < 8f ? 0f : Math.Sign(dx) * 1f;
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, wanted, 0.15f);
            if (!NPC.noTileCollide)
                Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);
        }

        /// <summary>Is there a closed door in, or just beside, the body?</summary>
        private bool AtDoor()
        {
            int left = (int)((NPC.position.X - 6f) / 16f);
            int right = (int)((NPC.position.X + NPC.width + 6f) / 16f);
            int top = (int)(NPC.position.Y / 16f);
            int bottom = (int)((NPC.Bottom.Y - 1f) / 16f);

            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10)) continue;
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && (t.TileType == TileID.ClosedDoor || TileID.Sets.OpenDoorID[t.TileType] > -1))
                        return true;
                }
            return false;
        }

        private void Decide()
        {
            if (State == Flying)
            {
                bool arrived = Vector2.Distance(NPC.Center, Target) < 24f;
                if (NPC.ai[1] != 0f && (!arrived || Wait-- > 0f)) return;

                if (Main.rand.NextBool() && TryPickGround(out Point ground))
                    Head(ground, Landing);
                else
                    TakeOff();
            }
            else if (State == Landing)
            {
                if (Vector2.Distance(NPC.Bottom, Target) >= 20f) return;

                NPC.Bottom = Target;
                NPC.velocity = Vector2.Zero;
                State = Walking;
                Wait = Main.rand.Next(360, 900);
                Stroll(Main.rand.NextBool() ? 1 : -1);
            }
            else
            {
                if (Wait-- <= 0f || NPC.velocity.Y > 7f) { TakeOff(); return; }
                if (Math.Abs(NPC.ai[1] - NPC.Center.X) < 12f)
                {
                    Stroll(Main.rand.NextBool() ? 1 : -1);
                    return;
                }

                if (NPC.velocity.Y != 0f) return;
                int way = Math.Sign(NPC.ai[1] - NPC.Center.X);

                // turn back from drops and lava
                if (!SafeAhead(way)) { Stroll(-way); return; }

                // hop over small walls, fly over anything bigger
                if (NPC.collideX)
                {
                    if (++Blocked > 3f) TakeOff();
                    else { NPC.velocity.Y = -6f; NPC.netUpdate = true; }
                }
            }
        }

        private void Head(Point spot, float state)
        {
            NPC.ai[1] = spot.X;
            NPC.ai[2] = spot.Y;
            State = state;
            Wait = Main.rand.Next(30, 150);
            NPC.netUpdate = true;
        }

        private void TakeOff()
        {
            if (State == Walking) NPC.velocity.Y = -3f;
            Head(PickAir(), Flying);
        }

        private void Stroll(int way)
        {
            NPC.ai[1] = NPC.Center.X + way * Main.rand.Next(4, 20) * 16;
            Blocked = 0f;
            NPC.netUpdate = true;
        }

        private bool SafeAhead(int way)
        {
            int x = (int)((NPC.Center.X + way * 18f) / 16f);
            int feet = (int)(NPC.Bottom.Y / 16f);
            for (int y = feet - 1; y <= feet + 3; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) return false;
                if (Main.tile[x, y].LiquidAmount > 0 && Main.tile[x, y].LiquidType == LiquidID.Lava) return false;
                if (y >= feet && Stands(x, y)) return true;
            }
            return false;
        }

        private static bool Stands(int x, int y)
        {
            Tile t = Main.tile[x, y];
            return t.HasUnactuatedTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]);
        }

        /// <summary>Looks down from (x, top) for a dry floor with room to stand on it.</summary>
        public static bool FindFloor(int x, int top, int bottom, out Point spot)
        {
            spot = default;
            for (int y = top; y <= bottom; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) return false;
                if (!Stands(x, y)) continue;

                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = 1; dy <= 3; dy++)
                    {
                        Tile above = Main.tile[x + dx, y - dy];
                        if (above.LiquidAmount > 0 || (above.HasUnactuatedTile && Main.tileSolid[above.TileType]))
                            return false;
                    }
                spot = new Point(x * 16 + 8, y * 16);
                return true;
            }
            return false;
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter++;
            int step = (int)(NPC.frameCounter / 8) % 4;
            int frame = step;
            if (State == Walking)
                frame = 4 + (Math.Abs(NPC.velocity.X) < 0.15f ? 0 : step);
            NPC.frame.Y = (NPC.whoAmI % 3 * 8 + frame) * frameHeight;
        }
    }
}
