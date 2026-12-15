using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Items.Gear;

namespace ScriptureMod.Content.Projectiles
{
    /// <summary>The glowing bolt each ore's staff fires. Colour, debuff and healing come from OreData.</summary>
    public abstract class OreBolt : ModProjectile
    {
        protected abstract int OreIndex { get; }
        private OreData.Info Ore => OreData.All[OreIndex];

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 2;
            Projectile.timeLeft = 150;
            Projectile.extraUpdates = 1;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            Color c = Ore.Color;
            Lighting.AddLight(Projectile.Center, c.ToVector3() * 0.55f);
            Projectile.rotation += 0.2f;
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted, Vector2.Zero, 0, c, 1.1f);
                d.noGravity = true;
                d.velocity *= 0.2f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(Ore.Buff, Ore.BuffTicks);
            if (Ore.Heal > 0 && Projectile.owner == Main.myPlayer)
            {
                Player owner = Main.player[Projectile.owner];
                if (owner.statLife < owner.statLifeMax2) owner.Heal(Ore.Heal);
            }
        }

        public override void OnKill(int timeLeft)
        {
            SoundEngine.PlaySound(SoundID.Item10, Projectile.position);
            for (int i = 0; i < 10; i++)
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.TintableDustLighted, 0f, 0f, 0, Ore.Color, 1.3f);
                d.noGravity = true;
                d.velocity *= 1.4f;
            }
        }
    }
}
