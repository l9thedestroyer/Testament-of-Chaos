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
    /// <summary>Shared setup for everything Abaddon uses.</summary>
    public abstract class AbaddonProjectile : ModProjectile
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

        protected static bool Warden(float index, out Abaddon boss)
        {
            int i = (int)index;
            boss = i >= 0 && i < Main.maxNPCs && Main.npc[i].active ? Main.npc[i].ModNPC as Abaddon : null;
            return boss != null;
        }

        /// <summary>A run of chain links from one point to another.</summary>
        public static void DrawChain(Vector2 from, Vector2 to, Color colour)
        {
            Texture2D link = ModContent.Request<Texture2D>("ScriptureMod/Content/NPCs/Bosses/Abaddon_Chain").Value;
            Vector2 step = to - from;
            float length = step.Length();
            if (length < 1f) return;
            step /= length;
            float turn = step.ToRotation() + MathHelper.PiOver2;
            for (float d = 0f; d < length; d += link.Height - 4)
                Main.EntitySpriteDraw(link, from + step * d - Main.screenPosition, null, colour, turn,
                    link.Size() / 2f, 1f, SpriteEffects.None);
        }
    }

    /// <summary>The arc of the key. No picture of its own: the boss draws the key. ai0 = boss, ai1 = direction.</summary>
    public class KeySlash : AbaddonProjectile
    {
        private const float Reach = 170f;

        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = Abaddon.SwingTicks;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (!Warden(Projectile.ai[0], out Abaddon boss))
            {
                Projectile.Kill();
                return;
            }
            Projectile.Center = boss.NPC.Center;
            float angle = boss.SwingAngle(++Projectile.localAI[0], Projectile.ai[1]);
            Projectile.rotation = angle;
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = Projectile.Center + angle.ToRotationVector2() * Main.rand.NextFloat(60f, Reach);
                Dust.NewDustPerfect(at, DustID.Torch, Vector2.Zero, 0, default, 2f).noGravity = true;
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float unused = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center,
                Projectile.Center + Projectile.rotation.ToRotationVector2() * Reach, 36f, ref unused);
        }

        public override bool PreDraw(ref Color lightColor) => false;
    }

    /// <summary>A tear in the air. Opens, then spews five locusts at the nearest player.</summary>
    public class AbyssRift : AbaddonProjectile
    {
        private const int Open = 40, Every = 10, Count = 5;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = Open + Every * Count + 12;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => false;

        public override void AI()
        {
            int age = (int)++Projectile.localAI[0];
            if (age == 1) SoundEngine.PlaySound(SoundID.Item103, Projectile.Center);
            Lighting.AddLight(Projectile.Center, 0.5f, 0.1f, 0.6f);
            if (Main.rand.NextBool(2))
                Dust.NewDust(Projectile.Center - new Vector2(10f, 30f), 20, 60, DustID.Shadowflame);

            if (age < Open || (age - Open) % Every != 0 || (age - Open) / Every >= Count) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            Player player = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            Vector2 aim = Projectile.DirectionTo(player.Center).RotatedByRandom(0.45f) * 7f;
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, aim,
                ModContent.ProjectileType<ShadowLocust>(), Projectile.damage, 2f, Main.myPlayer);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tear = TextureAssets.Projectile[Type].Value;
            float wide = MathHelper.Clamp(Projectile.localAI[0] / Open, 0.15f, 1f) * MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);
            Main.EntitySpriteDraw(tear, Projectile.Center - Main.screenPosition, null, Color.White, 0f, tear.Size() / 2f,
                new Vector2(wide, 1f), SpriteEffects.None);
            return false;
        }
    }

    /// <summary>A shadow locust. Turns a little toward you at first, then flies straight.</summary>
    public class ShadowLocust : AbaddonProjectile
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 220;
        }

        public override void AI()
        {
            float age = ++Projectile.localAI[0];
            if (age < 45f)
            {
                Player player = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(player.Center) * 7f, 0.025f);
            }
            Projectile.velocity = Projectile.velocity.RotatedBy(Math.Sin(age / 6f) * 0.025);
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.spriteDirection = Projectile.velocity.X >= 0f ? 1 : -1;
            if (Projectile.spriteDirection < 0) Projectile.rotation += MathHelper.Pi;
            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame, Vector2.Zero).noGravity = true;
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }

    /// <summary>
    /// The burning chain from the planted key to one player. ai0 = player, ai1 = boss.
    /// Stray past the ring and it yanks you back and hurts.
    /// </summary>
    public class WardenChain : AbaddonProjectile
    {
        private const float Radius = 420f;
        private const int Grace = 45;

        public override string Texture => "ScriptureMod/Content/NPCs/Bosses/Abaddon_Chain";

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 360;
            Projectile.netImportant = true;
        }

        public override bool ShouldUpdatePosition() => false;

        private Player Held => Main.player[(int)Projectile.ai[0]];
        private bool Strayed => Projectile.localAI[0] > Grace && Held.Distance(Projectile.Center) > Radius;

        public override void AI()
        {
            Projectile.localAI[0]++;
            Player player = Held;
            if (!Warden(Projectile.ai[1], out Abaddon boss) || boss.Current != Abaddon.State.Tether ||
                !player.active || player.dead || player.Distance(Projectile.Center) > 1600f)   // recalled home
            {
                if (Projectile.localAI[0] > 5) Projectile.Kill();
                return;
            }

            // each player moves on their own machine, so the pull happens there
            if (Strayed && player.whoAmI == Main.myPlayer)
                Yank(player);

            for (int i = 0; i < 3; i++)
            {
                Vector2 ring = Projectile.Center + Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Radius;
                Dust.NewDustPerfect(ring, DustID.Torch, Vector2.Zero, 0, default, 1.4f).noGravity = true;
            }
        }

        private void Yank(Player player)
        {
            player.RemoveAllGrapplingHooks();
            player.velocity = player.DirectionTo(Projectile.Center) * 13f;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
            Strayed && targetHitbox == Held.Hitbox;

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            target.AddBuff(BuffID.OnFire, 120);
            Yank(target);       // overrides the knockback
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawChain(Projectile.Center + new Vector2(0f, -20f), Held.Center, Strayed ? Color.Red : new Color(255, 170, 90));
            return false;
        }
    }

    /// <summary>A chain hanging in the air before an ambush. ai0 = 1 for the one he's coming out of.</summary>
    public class HangingChain : AbaddonProjectile
    {
        public override string Texture => "ScriptureMod/Content/NPCs/Bosses/Abaddon_Chain";

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 75;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => false;

        public override void AI()
        {
            if (Projectile.ai[0] == 1f && Main.rand.NextBool(2))
                Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(30f, 70f), DustID.Torch,
                    Vector2.Zero, 0, default, 1.8f).noGravity = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            bool real = Projectile.ai[0] == 1f;
            float rattle = real ? (float)Math.Sin(Main.GameUpdateCount * 1.4f) * 7f : 0f;
            float fade = Math.Min(1f, Projectile.timeLeft / 15f);
            DrawChain(Projectile.Center + new Vector2(0f, -600f), Projectile.Center + new Vector2(rattle, 70f),
                (real ? new Color(255, 90, 40) : new Color(110, 110, 120)) * fade);
            return false;
        }
    }

    /// <summary>The rising ash of phase 2. Covers everything below Abaddon.AshLevel. ai0 = boss.</summary>
    public class AshFlood : AbaddonProjectile
    {
        public override string Texture => "Terraria/Images/MagicPixel";

        public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 4000;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.timeLeft = 2;
            Projectile.netImportant = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (!Warden(Projectile.ai[0], out Abaddon boss) || !boss.Unbound)
            {
                // give a fresh flood a moment for the boss to sync
                if (++Projectile.localAI[1] > 60f) Projectile.Kill();
                else Projectile.timeLeft = 2;
                return;
            }
            Projectile.localAI[1] = 0f;
            Projectile.localAI[0]++;
            Projectile.timeLeft = 2;
            if (!Main.dedServ)
            {
                Projectile.Center = new Vector2(Main.LocalPlayer.Center.X, boss.AshLevel);
                for (int i = 0; i < 3; i++)
                    Dust.NewDust(new Vector2(Projectile.Center.X + Main.rand.Next(-900, 900), boss.AshLevel - 8f), 8, 8,
                        Main.rand.NextBool(4) ? DustID.Torch : DustID.Smoke, 0f, -1.5f, 100, default, 1.5f);
            }
        }

        public override bool? CanDamage() => Projectile.localAI[0] > 60f ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
            Warden(Projectile.ai[0], out Abaddon boss) && boss.Unbound && targetHitbox.Bottom > boss.AshLevel + 10f;

        public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.Darkness, 120);

        public override bool PreDraw(ref Color lightColor)
        {
            if (!Warden(Projectile.ai[0], out Abaddon boss)) return false;

            const int Column = 16;
            float level = boss.AshLevel;
            int start = (int)(Main.screenPosition.X / Column) * Column - Column * 4;
            for (int x = start; x < Main.screenPosition.X + Main.screenWidth + Column * 4; x += Column)
            {
                float top = level + (float)Math.Sin(x / 60f + Main.GameUpdateCount / 20f) * 6f - Main.screenPosition.Y;
                float deep = Main.screenHeight + 200 - top;
                if (deep <= 0f) continue;
                Vector2 at = new(x - Main.screenPosition.X, top);
                Block(at, Column, deep, new Color(40, 30, 32) * 0.72f);
                Block(at, Column, 6f, new Color(255, 110, 40) * 0.8f);
            }
            return false;
        }

        private static void Block(Vector2 at, float wide, float tall, Color colour) =>
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, at, new Rectangle(0, 0, 1, 1), colour, 0f,
                Vector2.Zero, new Vector2(wide, tall), SpriteEffects.None);
    }
}
