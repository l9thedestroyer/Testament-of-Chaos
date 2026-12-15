using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Projectiles.Bosses
{
    public abstract class ScribeShot : ModProjectile
    {
        protected void Hostile(int size, int life)
        {
            Projectile.width = size;
            Projectile.height = size;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = life;
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }

    /// <summary>A letter of Metatron's script.</summary>
    public class ScribeGlyph : ScribeShot
    {
        public override void SetStaticDefaults() => Main.projFrames[Type] = 4;
        public override void SetDefaults() => Hostile(16, 240);

        public override void AI()
        {
            if (Projectile.localAI[0] == 0f)
            {
                Projectile.localAI[0] = 1f;
                Projectile.frame = Projectile.identity % 4;
            }
            Projectile.rotation = (float)Math.Sin((Projectile.timeLeft + Projectile.identity * 9) / 12f) * 0.25f;
            Lighting.AddLight(Projectile.Center, 0.7f, 0.55f, 0.15f);
        }
    }

    /// <summary>An orb of blank light.</summary>
    public class ScribeLight : ScribeShot
    {
        public override void SetDefaults() => Hostile(12, 260);
        public override void AI() => Lighting.AddLight(Projectile.Center, 0.8f, 0.8f, 0.7f);
    }

    /// <summary>A scythe-like quill. ai[1] = 1 makes it cause bleeding.</summary>
    public class QuillScythe : ScribeShot
    {
        public override void SetDefaults() => Hostile(30, 150);

        public override void AI()
        {
            Projectile.rotation += 0.35f * Math.Sign(Projectile.velocity.X == 0f ? 1f : Projectile.velocity.X);
            Projectile.velocity *= 0.99f;
            if (Main.rand.NextBool(2))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.RedTorch);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            if (Projectile.ai[1] == 1f) target.AddBuff(BuffID.Bleeding, 600);
        }
    }

    /// <summary>The Human Self's copy of your shot. ai[0] is the projectile it imitates.</summary>
    public class ReflectedShot : ScribeShot
    {
        private int Copied => Utils.Clamp((int)Projectile.ai[0], 1, TextureAssets.Projectile.Length - 1);

        public override void SetDefaults() => Hostile(16, 180);

        public override void AI() => Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

        public override bool PreDraw(ref Color lightColor)
        {
            Main.instance.LoadProjectile(Copied);
            Texture2D tex = TextureAssets.Projectile[Copied].Value;
            Rectangle frame = tex.Frame(1, System.Math.Max(1, Main.projFrames[Copied]));
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, new Color(255, 170, 170),
                Projectile.rotation, frame.Size() / 2f, 1f, SpriteEffects.None);
            return false;
        }
    }

    /// <summary>
    /// A bolt of the Human Self's chaos, tinted with a colour that keeps changing.
    /// ai[0] is the mode (0 straight, 1 speeds up as it flies), ai[1] the colour seed from 0 to 1.
    /// </summary>
    public class ChaosBolt : ScribeShot
    {
        public override string Texture => "ScriptureMod/Content/Projectiles/Bosses/ScribeLight";

        public override void SetDefaults() => Hostile(18, 320);

        private Color Tint => Main.hslToRgb((Projectile.ai[1] + Main.GlobalTimeWrappedHourly * 0.8f) % 1f, 1f, 0.6f);

        public override void AI()
        {
            if (Projectile.ai[0] == 1f && Projectile.velocity.Length() < 13f)
                Projectile.velocity *= 1.035f;

            Lighting.AddLight(Projectile.Center, Tint.ToVector3() * 0.6f);
            if (!Main.dedServ && Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, 267, Vector2.Zero, 0, Tint, 1.2f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Tint, Projectile.rotation,
                tex.Size() / 2f, 1.5f, SpriteEffects.None);
            return false;
        }
    }
}
