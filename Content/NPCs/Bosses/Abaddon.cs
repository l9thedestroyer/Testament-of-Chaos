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
    /// Abaddon, the Keybearer of the Pit: boss of the Hellbreach.
    /// Phase 1 cleaves twice with the key, then plants it and chains you to it.
    /// Phase 2 (half life) floods the arena with ash and ambushes from hanging chains.
    /// </summary>
    [AutoloadBossHead]
    public class Abaddon : ModNPC
    {
        // ---------------------------------------------------------------- tuning
        private const int BaseLife = 8000;          // the game raises this in Expert and Master
        private const int ContactDamage = 45;
        // hostile projectile damage is doubled by the game (more in Expert)
        private const int SlashDamage = 24;
        private const int LocustDamage = 14;
        private const int SnapDamage = 18;
        private const int AshDamage = 20;

        private const float AshRise = 128f;         // 8 tiles: where the flood first settles
        private const float AshSwell = 64f;         // then it swells 4 tiles up and down

        private const int TetherLength = 360;       // 6 seconds
        private const int WindUp = 40;
        public const int SwingTicks = 16;

        public enum State { Intro, Stalk, Cleave, Tether, Shatter, Ambush, Rifts }

        private static readonly State[] FirstCycle = { State.Cleave, State.Cleave, State.Tether };
        private static readonly State[] SecondCycle = { State.Ambush, State.Rifts };

        public State Current { get => (State)(int)NPC.ai[0]; private set => NPC.ai[0] = (int)value; }
        private ref float Timer => ref NPC.ai[1];
        private ref float Step => ref NPC.ai[2];
        public bool Unbound { get => NPC.ai[3] == 1f; private set => NPC.ai[3] = value ? 1f : 0f; }

        private Vector2 mark;           // tether anchor, or where an ambush was aimed
        private int chosen;             // which chain the ambush comes from
        private float swing;            // angle of the current cleave
        private float floorY, ashAge;

        private bool Server => Main.netMode != NetmodeID.MultiplayerClient;

        /// <summary>World height of the ash surface.</summary>
        public float AshLevel
        {
            get
            {
                const float rising = 240f;      // 4 seconds to settle
                float height = ashAge < rising
                    ? AshRise * ashAge / rising
                    : AshRise + AshSwell * (float)Math.Sin((ashAge - rising) / 90f);
                return floorY - height;
            }
        }

        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Abaddon, The Keybearer of the Pit");

        public override void SetStaticDefaults()
        {
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.OnFire] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 60;
            NPC.height = 140;
            NPC.lifeMax = BaseLife;
            NPC.damage = ContactDamage;
            NPC.defense = 14;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.npcSlots = 10f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.lavaImmune = true;
            NPC.value = Item.buyPrice(gold: 6);
            NPC.HitSound = SoundID.NPCHit2;
            NPC.DeathSound = SoundID.NPCDeath10;
            Music = MusicID.Boss2;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.Add(new FlavorTextBestiaryInfoElement(
                "The Angel of the Abyss, who unlocked the bottomless pit so Hell could climb into the mortal world. " +
                "A cold, relentless warden: to him the surface is just another cell block to lock down."));
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(mark.X);
            writer.Write(mark.Y);
            writer.Write((byte)chosen);
            writer.Write(swing);
            writer.Write(floorY);
            writer.Write(ashAge);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            mark = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            chosen = reader.ReadByte();
            swing = reader.ReadSingle();
            floorY = reader.ReadSingle();
            ashAge = reader.ReadSingle();
        }

        // ---------------------------------------------------------------- AI
        public override void AI()
        {
            NPC.TargetClosest(false);
            Player player = Main.player[NPC.target];

            if (!player.active || player.dead || NPC.Distance(player.Center) > 5000f)
            {
                NPC.velocity.Y += 0.4f;         // back down into the pit
                NPC.EncourageDespawn(10);
                return;
            }

            if (NPC.velocity.Length() < 9f)     // don't turn round in the middle of a strike
                NPC.direction = NPC.spriteDirection = player.Center.X > NPC.Center.X ? 1 : -1;
            Lighting.AddLight(NPC.Center, 0.9f, 0.35f, 0.15f);
            if (Main.rand.NextBool(3))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Torch, 0f, -2f);

            if (!Unbound && Current != State.Shatter && NPC.life < NPC.lifeMax / 2)
                Change(State.Shatter);

            Timer++;
            if (Unbound) ashAge++;

            switch (Current)
            {
                case State.Intro:
                    Glide(player);
                    if (Timer >= 90) Change(State.Stalk);
                    break;
                case State.Stalk: Stalk(player); break;
                case State.Cleave: Cleave(player); break;
                case State.Tether: Tether(player); break;
                case State.Shatter: Shatter(player); break;
                case State.Ambush: Ambush(player); break;
                case State.Rifts: Rifts(player); break;
            }

            // never wades in his own ash
            if (Unbound && Current != State.Ambush && NPC.Bottom.Y > AshLevel - 16f)
                NPC.velocity.Y = Math.Min(NPC.velocity.Y, -4f);
        }

        private void Change(State next)
        {
            Current = next;
            Timer = 0;
            NPC.Opacity = 1f;
            NPC.netUpdate = true;
        }

        /// <summary>Drifts to a spot beside the player.</summary>
        private void Glide(Player player)
        {
            Vector2 goal = player.Center + new Vector2(-NPC.direction * 260f, -40f);
            Vector2 move = (goal - NPC.Center) / 35f;
            if (move.Length() > 8f) move = Vector2.Normalize(move) * 8f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, move, 0.08f);
        }

        private void Stalk(Player player)
        {
            Glide(player);
            if (Timer < (Unbound ? 45 : 70)) return;

            State[] cycle = Unbound ? SecondCycle : FirstCycle;
            State next = cycle[(int)Step % cycle.Length];
            Step++;
            Change(next);
        }

        private int Shoot(Vector2 at, Vector2 velocity, int type, int damage, float ai0 = 0f, float ai1 = 0f, float knockback = 3f) =>
            Projectile.NewProjectile(NPC.GetSource_FromAI(), at, velocity, type, damage, knockback, Main.myPlayer, ai0, ai1);

        private void Rift(Vector2 at) => Shoot(at, Vector2.Zero, ModContent.ProjectileType<AbyssRift>(), LocustDamage);

        /// <summary>Dashes at the player and brings the key round in an arc.</summary>
        private void Strike(Player player)
        {
            swing = NPC.DirectionTo(player.Center).ToRotation();
            NPC.velocity = swing.ToRotationVector2() * 17f;
            NPC.netUpdate = true;
            SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
            if (Server)
                Shoot(NPC.Center, Vector2.Zero, ModContent.ProjectileType<KeySlash>(), SlashDamage, NPC.whoAmI, NPC.direction);
        }

        /// <summary>Angle of the key, this many ticks into a swing.</summary>
        public float SwingAngle(float ticks, float direction) =>
            swing + direction * MathHelper.Lerp(-1.9f, 1.6f, MathHelper.Clamp(ticks / SwingTicks, 0f, 1f));

        private void Cleave(Player player)
        {
            if (Timer < WindUp)
            {
                Glide(player);
                swing = NPC.DirectionTo(player.Center).ToRotation();
            }
            else if (Timer == WindUp)
                Strike(player);
            else if (Timer > WindUp + SwingTicks)
                NPC.velocity *= 0.85f;

            if (Timer == WindUp + 8 && Server)
                foreach (int side in new[] { -1, 1 })
                    Rift(player.Center + new Vector2(side * 260f, -150f));

            if (Timer >= 120) Change(State.Stalk);
        }

        /// <summary>Plants the key and chains every nearby player to it.</summary>
        private void Tether(Player player)
        {
            if (Timer < WindUp)
            {
                Vector2 goal = player.Center + new Vector2(-NPC.direction * 140f, -40f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (goal - NPC.Center) / 12f, 0.15f);
                return;
            }

            if (Timer == WindUp)
            {
                mark = GoldenGlass.GroundAt(NPC.Center + new Vector2(NPC.direction * 30f, 0f));
                NPC.netUpdate = true;
                SoundEngine.PlaySound(SoundID.Item14, mark);
                SoundEngine.PlaySound(SoundID.Unlock, mark);
                if (Server)
                    foreach (Player other in Main.player)
                        if (other.active && !other.dead && other.Distance(mark) < 900f)
                            Shoot(mark, Vector2.Zero, ModContent.ProjectileType<WardenChain>(), SnapDamage,
                                other.whoAmI, NPC.whoAmI, 0f);
            }

            // keeps watch near the key and calls rifts while you're held
            Vector2 post = mark + new Vector2((float)Math.Sin(Timer / 40f) * 200f, -150f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (post - NPC.Center) / 30f, 0.1f);
            if (Timer > WindUp + 45 && (Timer - WindUp) % 90 == 0 && Server)
                Rift(NPC.Center + new Vector2(0f, -90f));

            if (Timer >= WindUp + TetherLength) Change(State.Stalk);
        }

        /// <summary>Breaks the censer and lets the ash loose. It can't be hurt meanwhile.</summary>
        private void Shatter(Player player)
        {
            NPC.velocity *= 0.9f;
            NPC.dontTakeDamage = true;
            for (int i = 0; i < 4; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Smoke,
                    Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, 6f), 100, default, 2f);

            if (Timer == 1) SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            if (Timer == 60)
            {
                SoundEngine.PlaySound(SoundID.Shatter, NPC.Center);
                floorY = GoldenGlass.GroundAt(player.Bottom).Y;
                ashAge = 0f;
                Unbound = true;
                Step = 0;
                if (Server)
                    Shoot(player.Center, Vector2.Zero, ModContent.ProjectileType<AshFlood>(), AshDamage, NPC.whoAmI, 0f, 0f);
                NPC.netUpdate = true;
            }
            if (Timer < 120) return;

            NPC.dontTakeDamage = false;
            Change(State.Stalk);
        }

        private Vector2 ChainSpot(int index)
        {
            Vector2 at = mark + index switch
            {
                0 => new Vector2(-400f, -60f),
                1 => new Vector2(0f, -300f),
                _ => new Vector2(400f, -60f),
            };
            at.Y = Math.Min(at.Y, AshLevel - 100f);
            return at;
        }

        /// <summary>Three chains drop; one rattles and glows. He comes out of that one. Three times over.</summary>
        private void Ambush(Player player)
        {
            const int One = 120, Appear = 50, Hit = 70;
            int t = (int)(Timer - 1) % One;

            if (t == 0)
            {
                mark = player.Center;
                if (Server)
                {
                    chosen = Main.rand.Next(3);
                    for (int i = 0; i < 3; i++)
                        Shoot(ChainSpot(i), Vector2.Zero, ModContent.ProjectileType<HangingChain>(), 0,
                            i == chosen ? 1f : 0f);
                }
                NPC.netUpdate = true;
                SoundEngine.PlaySound(SoundID.Item52, player.Center);
            }

            if (t < Appear)
            {
                // fades into the chains; can't be hurt or hurt you while unseen
                NPC.velocity *= 0.8f;
                NPC.Opacity = MathHelper.Clamp(1f - t / 20f, 0f, 1f);
            }
            else if (t == Appear)
            {
                NPC.Center = ChainSpot(chosen);
                NPC.velocity = Vector2.Zero;
                NPC.Opacity = 1f;
                NPC.netUpdate = true;
                swing = NPC.DirectionTo(player.Center).ToRotation();
                for (int i = 0; i < 30; i++)
                    Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Shadowflame);
            }
            else if (t == Hit)
                Strike(player);
            else if (t > Hit + SwingTicks)
                NPC.velocity *= 0.86f;

            NPC.dontTakeDamage = NPC.Opacity < 0.5f;
            if (Timer >= One * 3) Change(State.Stalk);
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => NPC.Opacity > 0.5f;

        private void Rifts(Player player)
        {
            Glide(player);
            if ((Timer == 20 || Timer == 70) && Server)
            {
                float y = Math.Min(player.Center.Y - 160f, AshLevel - 120f);
                foreach (int side in new[] { -1, 1 })
                    Rift(new Vector2(player.Center.X + side * (Timer == 20 ? 300f : 180f), y));
            }
            if (Timer >= 150) Change(State.Stalk);
        }

        // ---------------------------------------------------------------- drops
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<KeyToThePit>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShacklesOfTheAbyss>()));
        }

        public override void OnKill() => NPC.SetEventFlagCleared(ref DownedBosses.Abaddon, -1);

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            int count = NPC.life <= 0 ? 80 : 3;
            for (int i = 0; i < count; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Torch,
                    Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, 5f), 0, default, 1.6f);
        }

        // ---------------------------------------------------------------- drawing
        private Texture2D Part(string name) => ModContent.Request<Texture2D>(Texture + "_" + name).Value;

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (NPC.IsABestiaryIconDummy) return true;

            float seen = NPC.Opacity;
            Vector2 bob = new(0f, (float)Math.Sin(Main.GameUpdateCount / 18f) * 4f);
            Vector2 at = NPC.Center - screenPos + bob;
            int dir = NPC.spriteDirection;
            SpriteEffects flip = dir > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            Color lit = Color.Lerp(drawColor, Color.White, 0.45f) * seen;

            Texture2D body = Terraria.GameContent.TextureAssets.Npc[Type].Value;
            spriteBatch.Draw(body, at + new Vector2(0f, -12f), null, lit, NPC.velocity.X * 0.012f, body.Size() / 2f, 1f, flip, 0f);

            // the censer swings from the off hand until he breaks it
            if (!Unbound)
            {
                Texture2D censer = Part("Censer");
                float rock = (float)Math.Sin(Main.GameUpdateCount / 16f) * 0.5f - NPC.velocity.X * 0.05f;
                Vector2 hand = at + new Vector2(-dir * 38f, -12f);
                spriteBatch.Draw(censer, hand, null, lit, rock, new Vector2(censer.Width / 2f, 2f), 1f, SpriteEffects.None, 0f);
                if (Main.rand.NextBool(4))
                    Dust.NewDust(hand + screenPos + new Vector2(-8f, 36f), 16, 8, DustID.Smoke, 0f, -1.5f, 120);
            }

            Texture2D key = Part("Key");
            Vector2 grip = new(key.Width / 2f, key.Height - 14f);
            bool planted = Current == State.Tether && Timer >= WindUp;
            if (planted)
            {
                // head down in the ground
                Vector2 top = mark - screenPos + new Vector2(0f, -key.Height + 26f);
                spriteBatch.Draw(key, top, null, Color.White, MathHelper.Pi, grip, 1f, SpriteEffects.None, 0f);
            }
            else
            {
                float angle = KeyAngle(dir);
                spriteBatch.Draw(key, at + new Vector2(dir * 26f, -6f), null, Color.White * seen,
                    angle + MathHelper.PiOver2, grip, 1f, SpriteEffects.None, 0f);
            }
            return false;
        }

        /// <summary>Dragged behind him, raised to strike, or mid-swing.</summary>
        private float KeyAngle(int dir)
        {
            float t = -1f;
            if (Current == State.Cleave) t = Timer - WindUp;
            else if (Current == State.Ambush && (Timer - 1) % 120 >= 50) t = (Timer - 1) % 120 - 70;
            else if (Current == State.Tether) return -MathHelper.PiOver2;

            if (t >= 0f && t <= SwingTicks + 10f) return SwingAngle(t, dir);
            if (t < 0f && t > -40f) return SwingAngle(0f, dir);
            return MathHelper.PiOver2 + dir * 0.9f;      // trailing along the ground
        }
    }
}
