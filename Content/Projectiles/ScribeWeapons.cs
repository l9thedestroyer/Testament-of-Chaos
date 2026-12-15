using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Players;
using ScriptureMod.Content.Buffs;

namespace ScriptureMod.Content.Projectiles
{
    /// <summary>
    /// Whatever the Unwritten Page wrote. ai[0]: 0 pierces, 1 bounces, 2 seeks, 3 splits, 4 bursts.
    /// ai[1] = 1 marks a splinter.
    /// </summary>
    public class ChaosInk : ModProjectile
    {
        public const int Kinds = 5;
        private int Kind => (int)Projectile.ai[0];

        public override void SetStaticDefaults() => Main.projFrames[Type] = Kinds;

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.timeLeft = 180;
            Projectile.penetrate = 3;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        public override void AI()
        {
            Projectile.frame = Math.Clamp(Kind, 0, Kinds - 1);
            Projectile.rotation += 0.15f;
            Lighting.AddLight(Projectile.Center, 0.4f, 0.3f, 0.5f);

            if (Kind == 2)
            {
                NPC best = null;
                float range = 420f;
                foreach (NPC npc in Main.npc)
                    if (npc.CanBeChasedBy() && npc.Distance(Projectile.Center) < range)
                    {
                        range = npc.Distance(Projectile.Center);
                        best = npc;
                    }
                if (best != null)
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                        Projectile.DirectionTo(best.Center) * 11f, 0.08f);
            }
            else if (Kind == 1)
                Projectile.velocity.Y += 0.18f;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Kind != 1) return true;
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X;
            if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * 0.9f;
            return --Projectile.penetrate <= 0;
        }

        public override void OnKill(int timeLeft)
        {
            if (Projectile.owner == Main.myPlayer && Projectile.ai[1] == 0f)
            {
                if (Kind == 3)
                    for (int i = 0; i < 4; i++)
                        Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center,
                            (MathHelper.PiOver2 * i + 0.8f).ToRotationVector2() * 7f, Type,
                            Projectile.damage / 2, Projectile.knockBack, Projectile.owner, 0f, 1f);
                if (Kind == 4)
                {
                    Projectile.Resize(96, 96);
                    Projectile.Damage();
                }
            }
            for (int i = 0; i < (Kind == 4 ? 30 : 8); i++)
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.PurpleTorch);
        }
    }

    /// <summary>The Quill of Dualities, thrust like a spear.</summary>
    public class QuillThrust : ModProjectile
    {
        public override string Texture => "ScriptureMod/Content/Items/Boss/QuillOfDualities";

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ownerHitCheck = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;    // once per thrust
            Projectile.timeLeft = 90;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            int duration = player.itemAnimationMax;
            player.heldProj = Projectile.whoAmI;
            if (Projectile.timeLeft > duration) Projectile.timeLeft = duration;

            Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float half = duration / 2f;
            float out01 = Projectile.timeLeft < half ? Projectile.timeLeft / half : (duration - Projectile.timeLeft) / half;
            Projectile.velocity = aim;
            // the projectile sits on the nib; velocity only holds the direction
            Projectile.Center = player.MountedCenter + aim * MathHelper.SmoothStep(34f, 124f, out01) - aim;
            Projectile.rotation = aim.ToRotation() + MathHelper.PiOver4;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                Main.player[Projectile.owner].MountedCenter, Projectile.Center, 18f, ref point);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            var quill = Main.player[Projectile.owner].GetModPlayer<ScribePlayer>();
            bool holy = quill.NextHitHoly;
            quill.NextHitHoly = !holy;
            target.AddBuff(holy ? ModContent.BuffType<HolyFire>() : BuffID.OnFire3, 240);
            for (int i = 0; i < 14; i++)
                Dust.NewDustDirect(target.position, target.width, target.height,
                    holy ? DustID.GoldFlame : DustID.Torch, 0f, -2f, 0, default, 1.8f).noGravity = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation,
                new Vector2(tex.Width - 2, 2), 1f, SpriteEffects.None);
            return false;
        }
    }
}
