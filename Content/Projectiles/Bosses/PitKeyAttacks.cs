using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Projectiles.Bosses
{
    /// <summary>The thrown key: flies out on its chain, shedding locusts, and is hauled back.</summary>
    public class PitKeyFlail : ModProjectile
    {
        private const int Out = 24, ShedEvery = 9;

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 18;
            Projectile.timeLeft = 300;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (player.dead || !player.active)
            {
                Projectile.Kill();
                return;
            }

            float age = ++Projectile.localAI[0];
            Projectile.rotation += 0.4f * player.direction;
            if (age > Out)
            {
                float speed = System.Math.Min(10f + (age - Out), 24f);
                Projectile.velocity = Projectile.DirectionTo(player.Center) * speed;
                if (Projectile.Distance(player.Center) < speed + 8f)
                    Projectile.Kill();
            }

            player.heldProj = Projectile.whoAmI;
            player.itemTime = player.itemAnimation = 2;
            player.ChangeDir(Projectile.Center.X > player.Center.X ? 1 : -1);

            if (age % ShedEvery == 0 && Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center,
                    Main.rand.NextVector2Unit() * 6f, ModContent.ProjectileType<PitLocust>(),
                    Projectile.damage / 2, 1f, Projectile.owner);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            AbaddonProjectile.DrawChain(Main.player[Projectile.owner].Center, Projectile.Center, lightColor);
            Texture2D head = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(head, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation,
                head.Size() / 2f, 1f, SpriteEffects.None);
            return false;
        }
    }

    /// <summary>A friendly shadow locust that seeks enemies.</summary>
    public class PitLocust : ModProjectile
    {
        public override string Texture => "ScriptureMod/Content/Projectiles/Bosses/ShadowLocust";

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 90;
        }

        public override void AI()
        {
            NPC best = null;
            float range = 450f;
            foreach (NPC npc in Main.npc)
                if (npc.CanBeChasedBy() && Projectile.Distance(npc.Center) < range &&
                    Collision.CanHitLine(Projectile.Center, 1, 1, npc.position, npc.width, npc.height))
                {
                    best = npc;
                    range = Projectile.Distance(npc.Center);
                }
            if (best != null)
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(best.Center) * 11f, 0.08f);

            Projectile.spriteDirection = Projectile.velocity.X >= 0f ? 1 : -1;
            Projectile.rotation = Projectile.velocity.ToRotation() + (Projectile.spriteDirection < 0 ? MathHelper.Pi : 0f);
            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame, Vector2.Zero).noGravity = true;
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;
    }
}
