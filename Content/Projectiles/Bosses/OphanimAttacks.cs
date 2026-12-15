using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.NPCs.Bosses;

namespace ScriptureMod.Content.Projectiles.Bosses
{
    /// <summary>Shared setup for everything Ophanim throws.</summary>
    public abstract class OphanimProjectile : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        protected static bool Boss(float index, out NPC boss)
        {
            int i = (int)index;
            boss = i >= 0 && i < Main.maxNPCs ? Main.npc[i] : null;
            return boss != null && boss.active && boss.type == ModContent.NPCType<Ophanim>();
        }

        protected static bool Touches(Rectangle target, Vector2 from, Vector2 to, float width)
        {
            float unused = 0f;
            return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), from, to, width, ref unused);
        }
    }

    /// <summary>One line of the laser grid: a thin warning, then the beam. ai0 = angle, ai1 = warning ticks.</summary>
    public class HolyBeam : OphanimProjectile
    {
        private const float Half = 1400f;
        private const int Live = 22;

        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 600;
        }

        public override bool ShouldUpdatePosition() => false;
        private bool Firing => Projectile.localAI[0] >= Projectile.ai[1];

        public override void AI()
        {
            Projectile.localAI[0]++;
            if (Projectile.localAI[0] == Projectile.ai[1])
                SoundEngine.PlaySound(SoundID.Item33, Main.LocalPlayer.Center);
            if (Projectile.localAI[0] >= Projectile.ai[1] + Live)
                Projectile.Kill();
        }

        public override bool? CanDamage() => Firing ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 along = Projectile.ai[0].ToRotationVector2() * Half;
            return Touches(targetHitbox, Projectile.Center - along, Projectile.Center + along, 18f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Firing)
            {
                Line(26f, new Color(255, 200, 80, 0) * 0.8f);
                Line(10f, Color.White);
            }
            else
                Line(3f, new Color(255, 225, 130, 0) * (0.25f + 0.6f * Projectile.localAI[0] / Projectile.ai[1]));
            return false;
        }

        private void Line(float thick, Color colour) =>
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, Projectile.Center - Main.screenPosition,
                new Rectangle(0, 0, 1, 1), colour, Projectile.ai[0], new Vector2(0.5f),
                new Vector2(Half * 2f, thick), SpriteEffects.None);
    }

    /// <summary>Four turning spokes of fire, each with a gap. ai0 = start angle, ai1 = direction, ai2 = boss.</summary>
    public class HolyFireWheel : OphanimProjectile
    {
        public const int Warmup = 90, Active = 360;
        private const int Spokes = 4;
        private const float Inner = 110f, Outer = 1100f, GapSize = 144f, FlameStep = 22f;
        private static readonly float[] GapStart = { 300f, 520f, 220f, 420f };   // distance from the boss

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = Warmup + Active;
        }

        public override bool ShouldUpdatePosition() => false;
        private bool Burning => Projectile.localAI[0] >= Warmup;

        private float Angle(int spoke)
        {
            float speed = 0.0065f;
            if (Boss(Projectile.ai[2], out NPC boss) && ((Ophanim)boss.ModNPC).Fractured) speed = 0.008f;
            float turned = Math.Max(0f, Projectile.localAI[0] - Warmup) * speed * Projectile.ai[1];
            return Projectile.ai[0] + turned + MathHelper.TwoPi * spoke / Spokes;
        }

        public override void AI()
        {
            Projectile.localAI[0]++;
            if (!Boss(Projectile.ai[2], out NPC boss) || ((Ophanim)boss.ModNPC).Current == Ophanim.State.Break)
                Projectile.Kill();
            else if (Projectile.localAI[0] == Warmup)
                SoundEngine.PlaySound(SoundID.Item45, Projectile.Center);
        }

        public override bool? CanDamage() => Burning ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            for (int s = 0; s < Spokes; s++)
            {
                Vector2 dir = Angle(s).ToRotationVector2();
                if (Touches(targetHitbox, Projectile.Center + dir * Inner, Projectile.Center + dir * GapStart[s], 18f) ||
                    Touches(targetHitbox, Projectile.Center + dir * (GapStart[s] + GapSize), Projectile.Center + dir * Outer, 18f))
                    return true;
            }
            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D flame = TextureAssets.Projectile[Type].Value;
            for (int s = 0; s < Spokes; s++)
            {
                Vector2 dir = Angle(s).ToRotationVector2();
                for (float d = Inner; d <= Outer; d += FlameStep)
                {
                    if (d > GapStart[s] && d < GapStart[s] + GapSize) continue;
                    float flicker = 1f + 0.18f * (float)Math.Sin(Main.GameUpdateCount * 0.3f + d);
                    Main.EntitySpriteDraw(flame, Projectile.Center + dir * d - Main.screenPosition, null,
                        Color.White * (Burning ? 1f : 0.3f), d, flame.Size() / 2f,
                        Burning ? flicker : 0.6f, SpriteEffects.None);
                }
            }
            return false;
        }
    }

    /// <summary>A weeping eye that flies straight.</summary>
    public class WeepingEyeBolt : OphanimProjectile
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 220;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, 0.6f, 0.5f, 0.2f);
            if (Main.rand.NextBool(4))
                Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, Vector2.Zero).noGravity = true;
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }

    /// <summary>A broken outer ring: a buzzsaw that circles the boss and lunges at players. ai0 = boss, ai1 = which.</summary>
    public class BrokenRing : OphanimProjectile
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 64;
            Projectile.height = 64;
            Projectile.timeLeft = 2;
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            if (!Boss(Projectile.ai[0], out NPC boss))
            {
                Projectile.Kill();
                return;
            }
            Projectile.timeLeft = 2;
            float t = ++Projectile.localAI[0];
            bool first = Projectile.ai[1] == 0f;
            bool wheel = ((Ophanim)boss.ModNPC).Current == Ophanim.State.Wheel;

            // two uneven orbits so the pair never quite lines up
            float angle = t * (first ? 0.035f : -0.027f) + Projectile.ai[1] * MathHelper.Pi;
            float radius = wheel ? 90f : 230f + 110f * (float)Math.Sin(t * (first ? 0.021f : 0.033f));
            Vector2 goal = boss.Center + angle.ToRotationVector2() * radius;
            float speed = 18f;

            // every few seconds one of them leaves its orbit and goes for a player
            float beat = (t + (first ? 0f : 130f)) % 260f;
            Player player = Main.player[boss.target];
            if (!wheel && beat > 170f && player.active && !player.dead)
            {
                if (beat < 200f)        // shivers in place as a warning
                    goal = Projectile.Center + Main.rand.NextVector2Circular(6f, 6f);
                else
                {
                    goal = player.Center;
                    speed = 12f;
                }
            }

            Vector2 move = goal - Projectile.Center;
            if (move.Length() > speed) move = Vector2.Normalize(move) * speed;
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, move, 0.15f);
            Projectile.rotation += 0.35f;
            if (Main.rand.NextBool(3))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.GoldFlame);
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }

    /// <summary>A spike of golden glass that bursts from the ground. ai0 = ticks to wait; position = its base.</summary>
    public class GoldenGlass : OphanimProjectile
    {
        private const int Warn = 30, Grow = 8, Stay = 24;
        private const float Tall = 112f;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 600;
        }

        public override bool ShouldUpdatePosition() => false;

        private float Age => Projectile.localAI[0] - Projectile.ai[0] - Warn;
        private float Height => Age < 0 ? 0f : Tall * Math.Min(1f, Age / Grow);

        /// <summary>The nearest floor at or around this height, so the wave follows the terrain.</summary>
        public static Vector2 GroundAt(Vector2 from)
        {
            int x = (int)(from.X / 16f), y = (int)(from.Y / 16f);
            if (!WorldGen.InWorld(x, y, 45)) return from;
            if (WorldGen.SolidTile(x, y))
            {
                for (int up = 0; up < 20; up++)
                    if (!WorldGen.SolidTile(x, y - up)) return new Vector2(from.X, (y - up + 1) * 16);
            }
            else
            {
                for (int down = 0; down < 30; down++)
                {
                    Tile tile = Main.tile[x, y + down];
                    if (tile.HasUnactuatedTile && Main.tileSolid[tile.TileType])
                        return new Vector2(from.X, (y + down) * 16);
                }
            }
            return from;
        }

        public override void AI()
        {
            Projectile.localAI[0]++;
            if (Age < 0 && Age >= -Warn)
            {
                Dust dust = Dust.NewDustDirect(Projectile.Center - new Vector2(16f, 4f), 32, 4, DustID.GoldFlame, 0f, -2f);
                dust.noGravity = true;
            }
            if (Age == 0) SoundEngine.PlaySound(SoundID.Item27, Projectile.Center);
            if (Age >= Stay) Projectile.Kill();
        }

        public override bool? CanDamage() => Height > 0f ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
            Touches(targetHitbox, Projectile.Center, Projectile.Center - new Vector2(0f, Height), 22f);

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D glass = TextureAssets.Projectile[Type].Value;
            int shown = (int)Height;
            if (shown > 0)
                Main.EntitySpriteDraw(glass, Projectile.Center - Main.screenPosition, new Rectangle(0, 0, glass.Width, shown),
                    Color.White * 0.9f, 0f, new Vector2(glass.Width / 2f, shown), 1f, SpriteEffects.None);
            return false;
        }
    }
}
