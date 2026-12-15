using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Buffs;

namespace ScriptureMod.Content.Projectiles.Bosses
{
    /// <summary>One eye of the Compass of Order. Six fill a ring; the next ring is wider and turns the other way.</summary>
    public class OrderedEye : ModProjectile
    {
        private const int PerRing = 6;
        private const int FireEvery = 55;
        private const float SightRange = 600f;

        public override void SetStaticDefaults()
        {
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionSacrificable[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.minion = true;
            Projectile.minionSlots = 1f;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 30;
        }

        public override bool? CanCutTiles() => false;
        public override bool MinionContactDamage() => true;

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (owner.dead || !owner.active)
                owner.ClearBuff(ModContent.BuffType<OrderedEyesBuff>());
            if (!owner.HasBuff(ModContent.BuffType<OrderedEyesBuff>()))
                return;                 // no refresh, so it times out
            Projectile.timeLeft = 2;

            // my place in line among this player's eyes
            int place = 0, total = 0;
            foreach (Projectile other in Main.projectile)
                if (other.active && other.owner == Projectile.owner && other.type == Type)
                {
                    total++;
                    if (other.whoAmI < Projectile.whoAmI) place++;
                }

            int ring = place / PerRing;
            int inRing = System.Math.Min(PerRing, total - ring * PerRing);
            float turn = Main.GameUpdateCount * 0.035f * (ring % 2 == 0 ? 1f : -1f);
            float angle = turn + MathHelper.TwoPi * (place % PerRing) / inRing;
            Vector2 goal = owner.Center + angle.ToRotationVector2() * (72f + ring * 44f);

            Projectile.velocity = Vector2.Zero;
            Projectile.Center = Vector2.Distance(Projectile.Center, goal) > 600f
                ? goal : Vector2.Lerp(Projectile.Center, goal, 0.25f);
            Projectile.rotation = angle;
            Lighting.AddLight(Projectile.Center, 0.35f, 0.3f, 0.12f);

            if (Projectile.owner != Main.myPlayer || ++Projectile.localAI[0] < FireEvery) return;
            NPC target = FindTarget(owner);
            if (target == null) return;

            Projectile.localAI[0] = Main.rand.Next(10);
            var bolt = Projectile.NewProjectileDirect(Projectile.GetSource_FromAI(), Projectile.Center,
                Projectile.DirectionTo(target.Center) * 11f, ModContent.ProjectileType<OrderedEyeBolt>(),
                Projectile.damage, Projectile.knockBack, Projectile.owner);
            bolt.originalDamage = Projectile.originalDamage;
        }

        private NPC FindTarget(Player owner)
        {
            if (owner.HasMinionAttackTargetNPC)
            {
                NPC chosen = Main.npc[owner.MinionAttackTargetNPC];
                if (chosen.CanBeChasedBy() && Projectile.Distance(chosen.Center) < SightRange * 1.5f)
                    return chosen;
            }

            NPC best = null;
            float range = SightRange;
            foreach (NPC npc in Main.npc)
                if (npc.CanBeChasedBy() && Projectile.Distance(npc.Center) < range &&
                    Collision.CanHitLine(Projectile.position, Projectile.width, Projectile.height, npc.position, npc.width, npc.height))
                {
                    best = npc;
                    range = Projectile.Distance(npc.Center);
                }
            return best;
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }

    public class OrderedEyeBolt : ModProjectile
    {
        public override void SetStaticDefaults() => ProjectileID.Sets.MinionShot[Type] = true;

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 70;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, 0.4f, 0.35f, 0.15f);
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }
}
