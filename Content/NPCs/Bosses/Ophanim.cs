using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;
using ScriptureMod.Content.Items.Boss;
using ScriptureMod.Content.Projectiles.Bosses;

namespace ScriptureMod.Content.NPCs.Bosses
{
    /// <summary>
    /// Ophanim, the Shattered Throne: first boss of the Fallen City.
    /// Phase 1 repeats laser grid, wheel of holy fire and eye volley in a fixed order.
    /// Phase 2 (half life) breaks off two saw rings and adds ground slams with waves of golden glass.
    /// </summary>
    [AutoloadBossHead]
    public class Ophanim : ModNPC
    {
        // ---------------------------------------------------------------- tuning
        private const int BaseLife = 6000;          // the game raises this in Expert and Master
        private const int ContactDamage = 40;
        // the game doubles hostile projectile damage (more in Expert), so these are about half of what hits
        private const int BeamDamage = 18;
        private const int FireDamage = 16;
        private const int BoltDamage = 13;
        private const int SawDamage = 17;
        private const int GlassDamage = 18;

        private const float BeamSpacing = 240f;     // 15 tiles between grid lines
        private const int BeamWarmup = 60;          // ticks of warning before a grid fires

        public enum State { Intro, Hover, Grid, Wheel, Volley, Slam, Break }

        private static readonly State[] FirstCycle = { State.Grid, State.Wheel, State.Volley };
        private static readonly State[] SecondCycle = { State.Slam, State.Grid, State.Slam, State.Wheel, State.Volley };

        public State Current { get => (State)(int)NPC.ai[0]; private set => NPC.ai[0] = (int)value; }
        private ref float Timer => ref NPC.ai[1];
        private ref float Step => ref NPC.ai[2];                // place in the attack cycle
        public bool Fractured { get => NPC.ai[3] == 1f; private set => NPC.ai[3] = value ? 1f : 0f; }

        private Vector2 mark;       // grid centre or slam start
        private float spin;         // visual only
        private bool Server => Main.netMode != NetmodeID.MultiplayerClient;

        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Ophanim, The Shattered Throne");

        public override void SetStaticDefaults()
        {
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 150;
            NPC.height = 150;
            NPC.lifeMax = BaseLife;
            NPC.damage = ContactDamage;
            NPC.defense = 12;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.npcSlots = 10f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.lavaImmune = true;
            NPC.value = Item.buyPrice(gold: 4);
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            Music = MusicID.Boss3;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.Add(new FlavorTextBestiaryInfoElement(
                "A wheel within a wheel, meant to carry the divine chariot. Its rings cracked when the city fell. " +
                "It sees your free will as a flaw in the geometry, to be crushed into symmetry."));
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(mark.X);
            writer.Write(mark.Y);
        }

        public override void ReceiveExtraAI(BinaryReader reader) =>
            mark = new Vector2(reader.ReadSingle(), reader.ReadSingle());

        // ---------------------------------------------------------------- AI
        public override void AI()
        {
            NPC.TargetClosest(false);
            Player player = Main.player[NPC.target];

            if (!player.active || player.dead || NPC.Distance(player.Center) > 5000f)
            {
                NPC.velocity.Y -= 0.4f;
                NPC.EncourageDespawn(10);
                return;
            }

            spin += Fractured ? 0.06f : 0.025f;
            Lighting.AddLight(NPC.Center, 1.1f, 0.9f, 0.45f);
            DragDust();

            if (!Fractured && Current != State.Break && NPC.life < NPC.lifeMax / 2)
                Change(State.Break);

            Timer++;
            switch (Current)
            {
                case State.Intro:
                    Float(player, 0.5f);
                    if (Timer >= 90) Change(State.Hover);
                    break;
                case State.Hover: Hover(player); break;
                case State.Grid: Grid(player); break;
                case State.Wheel: Wheel(player); break;
                case State.Volley: Volley(); break;
                case State.Slam: Slam(player); break;
                case State.Break: Break(); break;
            }
        }

        private void Change(State next)
        {
            Current = next;
            Timer = 0;
            NPC.netUpdate = true;
        }

        /// <summary>Glides to a spot above the player.</summary>
        private void Float(Player player, float eagerness)
        {
            Vector2 goal = player.Center + new Vector2(0f, -220f + (float)Math.Sin(Main.GameUpdateCount / 40f) * 30f);
            Vector2 move = (goal - NPC.Center) / 40f * eagerness;
            float max = Fractured ? 11f : 8f;
            if (move.Length() > max) move = Vector2.Normalize(move) * max;
            NPC.velocity = Vector2.Lerp(NPC.velocity, move, 0.08f);
        }

        private void Hover(Player player)
        {
            Float(player, 1f);
            if (Timer < (Fractured ? 50 : 80)) return;

            State[] cycle = Fractured ? SecondCycle : FirstCycle;
            State next = cycle[(int)Step % cycle.Length];
            Step++;
            Change(next);
        }

        private int Shoot(Vector2 at, Vector2 velocity, int type, int damage, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) =>
            Projectile.NewProjectile(NPC.GetSource_FromAI(), at, velocity, type, damage, 2f, Main.myPlayer, ai0, ai1, ai2);

        /// <summary>Three waves: upright lines, level lines, then both.</summary>
        private void Grid(Player player)
        {
            Float(player, 0.3f);
            const int Wave = 105;
            int wave = (int)(Timer - 1) / Wave;

            if (wave < 3 && (Timer - 1) % Wave == 0)
            {
                mark = player.Center;
                NPC.netUpdate = true;
                SoundEngine.PlaySound(SoundID.Item15, player.Center);
                if (Server)
                {
                    // wave 0 and 1 run a line through where you stand; wave 2 boxes you into a cell
                    float shift = wave == 2 ? BeamSpacing / 2f : 0f;
                    for (int i = -5; i <= 5; i++)
                    {
                        float off = i * BeamSpacing + shift;
                        if (wave != 1) Beam(mark + new Vector2(off, 0f), MathHelper.PiOver2);
                        if (wave != 0) Beam(mark + new Vector2(0f, off), 0f);
                    }
                }
            }

            if (Timer >= Wave * 3) Change(State.Hover);
        }

        private void Beam(Vector2 centre, float angle) =>
            Shoot(centre, Vector2.Zero, ModContent.ProjectileType<HolyBeam>(), BeamDamage, angle, BeamWarmup);

        /// <summary>Stands still while four spokes of fire turn around it. Each spoke has one gap.</summary>
        private void Wheel(Player player)
        {
            NPC.velocity *= 0.85f;
            if (Timer == 30 && Server)
            {
                float start = NPC.DirectionTo(player.Center).ToRotation() + MathHelper.PiOver4;
                float turn = Step % 2 == 0 ? 1f : -1f;
                Shoot(NPC.Center, Vector2.Zero, ModContent.ProjectileType<HolyFireWheel>(), FireDamage, start, turn, NPC.whoAmI);
            }
            if (Timer >= 30 + HolyFireWheel.Warmup + HolyFireWheel.Active) Change(State.Hover);
        }

        /// <summary>Three evenly spaced rings of eye bolts, each turned half a step from the last.</summary>
        private void Volley()
        {
            NPC.velocity *= 0.92f;
            if (Timer % 40 == 0 && Timer <= 120)
            {
                SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                if (Server)
                {
                    int count = Fractured ? 16 : 12;
                    float half = (Timer / 40 % 2) * MathHelper.Pi / count;
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 dir = (MathHelper.TwoPi * i / count + half).ToRotationVector2();
                        Shoot(NPC.Center + dir * 60f, dir * 5f, ModContent.ProjectileType<WeepingEyeBolt>(), BoltDamage);
                    }
                }
            }
            if (Timer >= 160) Change(State.Hover);
        }

        /// <summary>Rises above the player, warns, drops, and sends golden glass along the ground. Twice.</summary>
        private void Slam(Player player)
        {
            const int Rise = 60, Hang = 30, Fall = 45, Rest = 45, One = Rise + Hang + Fall + Rest;
            float t = (Timer - 1) % One;

            if (t < Rise)
            {
                Vector2 goal = player.Center + new Vector2(0f, -380f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (goal - NPC.Center) / 12f, 0.15f);
            }
            else if (t < Rise + Hang)
            {
                NPC.velocity *= 0.7f;
                for (int i = 0; i < 3; i++)
                    Dust.NewDustPerfect(NPC.Center + new Vector2(Main.rand.NextFloat(-70f, 70f), Main.rand.NextFloat(80f, 400f)),
                        DustID.GoldFlame, Vector2.Zero).noGravity = true;
                if (t == Rise)
                {
                    mark = player.Center;
                    NPC.netUpdate = true;
                }
            }
            else if (t < Rise + Hang + Fall)
            {
                if (NPC.localAI[0] == 1f)        // already landed
                {
                    NPC.velocity = Vector2.Zero;
                    return;
                }
                NPC.velocity = new Vector2(0f, 20f);
                bool deepEnough = NPC.Bottom.Y >= mark.Y;
                if ((deepEnough && Collision.SolidCollision(NPC.BottomLeft - new Vector2(0f, 16f), NPC.width, 32)) ||
                    NPC.Bottom.Y > mark.Y + 260f)
                    Impact();
            }
            else
            {
                NPC.velocity *= 0.8f;
                NPC.localAI[0] = 0f;
            }

            if (Timer >= One * 2) Change(State.Hover);
        }

        private void Impact()
        {
            NPC.localAI[0] = 1f;
            NPC.velocity = Vector2.Zero;
            SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);
            SoundEngine.PlaySound(SoundID.Shatter, NPC.Bottom);
            for (int i = 0; i < 50; i++)
                Dust.NewDust(NPC.BottomLeft - new Vector2(0f, 20f), NPC.width, 20, DustID.GoldFlame,
                    Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, -1f), 0, default, 1.6f);

            if (!Server) return;
            for (int i = 1; i <= 14; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 at = new(NPC.Center.X + side * (40f + i * 64f), NPC.Bottom.Y);
                    Shoot(GoldenGlass.GroundAt(at), Vector2.Zero, ModContent.ProjectileType<GoldenGlass>(), GlassDamage, i * 6);
                }
        }

        /// <summary>The outer rings snap off. It can't be hurt while this happens.</summary>
        private void Break()
        {
            NPC.velocity *= 0.9f;
            NPC.dontTakeDamage = true;
            NPC.localAI[0] = 0f;
            for (int i = 0; i < 4; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame,
                    Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-7f, 7f), 0, default, 1.5f);

            if (Timer == 1) SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            if (Timer < 120) return;

            SoundEngine.PlaySound(SoundID.Shatter, NPC.Center);
            Fractured = true;
            NPC.dontTakeDamage = false;
            Step = 0;
            if (Server)
                for (int i = 0; i < 2; i++)
                    Shoot(NPC.Center, Vector2.Zero, ModContent.ProjectileType<BrokenRing>(), SawDamage, NPC.whoAmI, i);
            Change(State.Hover);
        }

        /// <summary>Sparks where the wedged pillars scrape the ground.</summary>
        private void DragDust()
        {
            if (Main.dedServ || Math.Abs(NPC.velocity.X) < 1f) return;
            foreach (int side in new[] { -1, 1 })
            {
                Vector2 tip = NPC.Center + new Vector2(side * 70f, 150f);
                if (Collision.SolidCollision(tip - new Vector2(8f), 16, 16))
                    Dust.NewDust(tip - new Vector2(8f), 16, 8, DustID.Stone, -NPC.velocity.X * 0.3f, -2f);
            }
        }

        // ---------------------------------------------------------------- drops
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<CompassOfOrder>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<FallenChariotWings>()));
        }

        public override void OnKill() => NPC.SetEventFlagCleared(ref DownedBosses.Ophanim, -1);

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            int count = NPC.life <= 0 ? 80 : 3;
            for (int i = 0; i < count; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame,
                    Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, 5f), 0, default, 1.3f);
        }

        // ---------------------------------------------------------------- drawing
        private Texture2D Part(string name) => ModContent.Request<Texture2D>(Texture + "_" + name).Value;

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (NPC.IsABestiaryIconDummy) return true;

            Vector2 at = NPC.Center - screenPos;
            Color lit = Color.Lerp(drawColor, Color.White, 0.55f);

            // broken cathedral pillars hanging out of the rings, swaying behind as it moves
            Texture2D pillar = Part("Pillar");
            float sway = MathHelper.Clamp(NPC.velocity.X * 0.06f, -0.6f, 0.6f);
            foreach (int side in new[] { -1, 1 })
                spriteBatch.Draw(pillar, at + new Vector2(side * 62f, 40f), null, lit, sway - side * 0.15f,
                    new Vector2(pillar.Width / 2f, 8f), 1f, SpriteEffects.None, 0f);

            // rings squash as they turn, like a gyroscope
            if (!Fractured) Ring(spriteBatch, Part("RingOuter"), at, lit, spin * 0.6f, spin);
            Ring(spriteBatch, Part("RingInner"), at, lit, -spin, spin * 1.4f + 1.5f);

            Texture2D core = Part("Core");
            float pulse = 1f + (float)Math.Sin(Main.GameUpdateCount / 14f) * 0.04f;
            spriteBatch.Draw(core, at, null, Color.White, 0f, core.Size() / 2f, pulse, SpriteEffects.None, 0f);
            return false;
        }

        private static void Ring(SpriteBatch spriteBatch, Texture2D texture, Vector2 at, Color colour, float turn, float tumble)
        {
            float squash = 0.35f + 0.65f * Math.Abs((float)Math.Cos(tumble));
            spriteBatch.Draw(texture, at, null, colour, turn, texture.Size() / 2f, new Vector2(1f, squash), SpriteEffects.None, 0f);
        }
    }
}
