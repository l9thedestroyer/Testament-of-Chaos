using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;
using ScriptureMod.Content.Biomes;
using ScriptureMod.Content.Items.Materials;

namespace ScriptureMod.Content.NPCs.Enemies
{
    /// <summary>Shared setup for the enemies of the Fallen City and the Hellbreach.</summary>
    public abstract class BreachEnemy : ModNPC
    {
        protected abstract bool Angelic { get; }
        /// <summary>Width, height, life, damage, defense.</summary>
        protected abstract (int, int, int, int, int) Stats { get; }

        public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 4;

        public override void SetDefaults()
        {
            var (width, height, life, damage, defense) = Stats;
            NPC.width = width;
            NPC.height = height;
            NPC.lifeMax = life;
            NPC.damage = damage;
            NPC.defense = defense;
            NPC.value = Item.buyPrice(silver: 4);
            NPC.knockBackResist = 0.3f;
            NPC.HitSound = Angelic ? SoundID.NPCHit5 : SoundID.NPCHit1;
            NPC.DeathSound = Angelic ? SoundID.NPCDeath7 : SoundID.NPCDeath2;
            NPC.lavaImmune = !Angelic;
        }

        /// <summary>Dust half the time (3-5), a soul 1 in 50.</summary>
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            int dust = Angelic ? ModContent.ItemType<AngelDust>() : ModContent.ItemType<DustOfDespair>();
            int soul = Angelic ? ModContent.ItemType<AngelSoul>() : ModContent.ItemType<DevilSoul>();
            npcLoot.Add(ItemDropRule.Common(dust, 2, 3, 5));
            npcLoot.Add(ItemDropRule.Common(soul, 50));
        }

        /// <summary>1 hit in 3 leaves a mark: Heaven slows, Hell burns.</summary>
        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            if (Main.rand.NextBool(3))
                target.AddBuff(Angelic ? BuffID.Slow : BuffID.OnFire, 150);
        }

        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            bool here = Angelic ? spawnInfo.Player.InModBiome<FallenCity>() : spawnInfo.Player.InModBiome<Hellbreach>();
            int y = spawnInfo.SpawnTileY;
            if (!here || spawnInfo.PlayerInTown || spawnInfo.Water ||
                NPC.AnyNPCs(ModContent.NPCType<Bosses.Ophanim>()) ||
                NPC.AnyNPCs(ModContent.NPCType<Bosses.Abaddon>()) ||
                SpawnAreas.InCity(spawnInfo.SpawnTileX, y))
                return 0f;
            return 0.35f;
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.spriteDirection = NPC.direction;
            NPC.frame.Y = (int)(++NPC.frameCounter / 8) % 4 * frameHeight;
        }
    }

    /// <summary>Drifts after the player, bouncing off walls, and lunges every few seconds.</summary>
    public abstract class BreachFlyer : BreachEnemy
    {
        protected virtual float Speed => 3.6f;

        private const int LungeEvery = 210;     // ticks between lunges
        private const int WindUp = 30;          // slows down this long first, so it can be dodged
        private const float LungeRange = 450f;

        public override void SetDefaults()
        {
            base.SetDefaults();
            NPC.aiStyle = -1;
            NPC.noGravity = true;
        }

        public override void AI()
        {
            NPC.TargetClosest();
            Player player = Main.player[NPC.target];
            Vector2 aim = player.dead ? -Vector2.UnitY : NPC.DirectionTo(player.Center);
            aim.Y += (float)Math.Sin((Main.GameUpdateCount + NPC.whoAmI * 31) / 20.0) * 0.5f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, aim * Speed, 0.03f);

            // ai[0] counts up to the next lunge (aiStyle -1 leaves it free, and the game syncs it)
            NPC.ai[0]++;
            if (NPC.ai[0] > LungeEvery - WindUp)
                NPC.velocity *= 0.92f;
            if (NPC.ai[0] >= LungeEvery)
            {
                NPC.ai[0] = 0;
                if (!player.dead && NPC.Distance(player.Center) < LungeRange &&
                    Collision.CanHitLine(NPC.position, NPC.width, NPC.height, player.position, player.width, player.height))
                {
                    NPC.velocity = NPC.DirectionTo(player.Center) * Speed * 2.5f;
                    NPC.netUpdate = true;
                }
            }

            if (NPC.collideX) NPC.velocity.X = -NPC.oldVelocity.X * 0.8f;
            if (NPC.collideY) NPC.velocity.Y = -NPC.oldVelocity.Y * 0.8f;
            NPC.direction = NPC.velocity.X > 0 ? 1 : -1;
        }
    }

    /// <summary>Walks and jumps like the game's fighters, day or night.</summary>
    public abstract class BreachWalker : BreachEnemy
    {
        public override void SetDefaults()
        {
            base.SetDefaults();
            NPC.aiStyle = NPCAIStyleID.Fighter;
            AIType = NPCID.GoblinScout;
        }
    }

    // ------------------------------------------------------------ Fallen City
    public class FallenCherub : BreachFlyer
    {
        protected override bool Angelic => true;
        protected override (int, int, int, int, int) Stats => (30, 34, 110, 28, 8);
    }

    public class ShatteredSentinel : BreachWalker
    {
        protected override bool Angelic => true;
        protected override (int, int, int, int, int) Stats => (26, 50, 220, 40, 14);
    }

    public class BrokenOphan : BreachFlyer
    {
        protected override bool Angelic => true;
        protected override float Speed => 4.6f;
        protected override (int, int, int, int, int) Stats => (36, 36, 160, 36, 12);
    }

    // ------------------------------------------------------------ Hellbreach
    public class BreachImp : BreachFlyer
    {
        protected override bool Angelic => false;
        protected override float Speed => 4.2f;
        protected override (int, int, int, int, int) Stats => (28, 36, 100, 32, 8);
    }

    public class Hellhound : BreachEnemy
    {
        protected override bool Angelic => false;
        protected override (int, int, int, int, int) Stats => (54, 34, 180, 42, 10);

        public override void SetDefaults()
        {
            base.SetDefaults();
            NPC.aiStyle = NPCAIStyleID.Unicorn;       // the charging run used by wolves
            AIType = NPCID.Wolf;
        }
    }

    public class CinderHusk : BreachWalker
    {
        protected override bool Angelic => false;
        protected override (int, int, int, int, int) Stats => (24, 50, 200, 38, 12);
    }
}
