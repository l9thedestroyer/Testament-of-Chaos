using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Common.Players;
using ScriptureMod.Content.Projectiles.Bosses;

namespace ScriptureMod.Content.NPCs.Bosses
{
    /// <summary>
    /// You, unchained. It wears your armour and hair (in multiplayer it flashes between everyone), has four times the health of the strongest person in the world and their defence and damage reduction, and flies
    /// around you throwing chaos, but hits much softer than you do. Killing it starts the finale in ScribePlayer.
    /// ai[0] is its age, ai[1] the current attack, ai[2] the time in that attack, ai[3] the copied player's index plus one.
    /// </summary>
    [AutoloadBossHead]
    public class HumanSelf : ModNPC
    {
        public const int FlashTicks = 24;           // in multiplayer it changes into the next person this often
        public const int HealthMultiplier = 4;      // its health compared with yours
        public const float DamageScale = 0.4f;      // its damage compared with your strongest weapon
        public const float HostileScale = 0.5f;     // enemy projectiles hit for double their damage value

        // how long each attack lasts, in ticks: rings, dashes, rain, volleys, warp
        private static readonly int[] Lengths = { 150, 150, 170, 130, 70 };

        private Player mirror;
        private int baseDamage = 20;
        private int strongest = -1;         // whose stats it uses

        private ref float Timer => ref NPC.ai[0];

        public override LocalizedText DisplayName => this.GetLocalization("DisplayName", () => "The Human Self");

        public override void SetStaticDefaults()
        {
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });
        }

        public override void SetDefaults()
        {
            NPC.width = 20;
            NPC.height = 42;
            NPC.lifeMax = 4000;
            NPC.damage = 30;
            NPC.defense = 10;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.lavaImmune = true;
            NPC.netAlways = true;
            NPC.HitSound = SoundID.PlayerHit;
            NPC.DeathSound = SoundID.PlayerKilled;
            Music = MusicID.Boss5;
        }

        private Player Original
        {
            get
            {
                int i = (int)NPC.ai[3] - 1;
                return i >= 0 && i < Main.maxPlayers ? Main.player[i] : null;
            }
        }

        // your strongest weapon in the hotbar
        private static int StrongestWeapon(Player player)
        {
            int best = 0;
            for (int i = 0; i < 10; i++)
            {
                Item item = player.inventory[i];
                if (item.IsAir || item.damage <= 0 || item.pick > 0 || item.axe > 0 || item.hammer > 0) continue;
                best = Math.Max(best, player.GetWeaponDamage(item));
            }
            return best > 0 ? best : 20;
        }

        public static int ActivePlayers()
        {
            int n = 0;
            for (int i = 0; i < Main.maxPlayers; i++)
                if (Main.player[i].active) n++;
            return n;
        }

        // the strongest person in the world: health, defence and your best weapon all count
        private static int StrongestPlayer()
        {
            int best = 0;
            float bestPower = float.MinValue;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active) continue;
                float power = p.statLifeMax2 + p.statDefense * 10f + StrongestWeapon(p) * 2f;
                if (power > bestPower)
                {
                    bestPower = power;
                    best = i;
                }
            }
            return best;
        }

        public override void AI()
        {
            if (NPC.ai[3] == 0f)
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                NPC.TargetClosest(false);
                NPC.ai[3] = NPC.target + 1;
                NPC.netUpdate = true;
            }

            // it does not outlive everyone
            bool anyone = false;
            for (int i = 0; i < Main.maxPlayers; i++)
                if (Main.player[i].active && !Main.player[i].dead) anyone = true;
            if (!anyone)
            {
                NPC.active = false;
                return;
            }

            // goes for whoever is closest
            if (Timer % 30f == 0f) NPC.TargetClosest(false);
            Player player = Main.player[Math.Clamp(NPC.target, 0, Main.maxPlayers - 1)];
            if (!player.active || player.dead)
            {
                NPC.TargetClosest(false);
                player = Main.player[Math.Clamp(NPC.target, 0, Main.maxPlayers - 1)];
            }

            // its stats are those of the strongest person in the world
            if (strongest < 0 || Timer % 60f == 0f || !Main.player[strongest].active)
            {
                strongest = StrongestPlayer();
                baseDamage = StrongestWeapon(Main.player[strongest]);
            }
            Player power = Main.player[strongest];

            // as tough as the strongest of you
            if (NPC.localAI[0] == 0f)
            {
                NPC.localAI[0] = 1f;
                NPC.lifeMax = Math.Max(1, power.statLifeMax2 * HealthMultiplier);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    NPC.life = NPC.lifeMax;
                    NPC.netUpdate = true;
                }
            }
            NPC.defense = power.statDefense;
            NPC.takenDamageMultiplier = Math.Max(0.1f, 1f - power.endurance);
            NPC.damage = Math.Max(1, (int)(baseDamage * DamageScale));       // touching it

            // it keeps changing into the next person
            if (Timer % FlashTicks == 0f && ActivePlayers() > 1 && !Main.dedServ)
                Puff(NPC.Center, 8, 1.6f);

            NPC.direction = NPC.spriteDirection = player.Center.X > NPC.Center.X ? 1 : -1;
            bool rage = NPC.life < NPC.lifeMax * 0.5f;
            float speed = MathHelper.Clamp(power.maxRunSpeed + 4f, 9f, 18f);

            // never lets you get away
            if (NPC.Distance(player.Center) > 2500f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.Center = player.Center + new Vector2(500f * -NPC.direction, -200f);
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
            }

            if (!Main.dedServ && Main.rand.NextBool(2))
                Puff(NPC.Center + Main.rand.NextVector2Circular(14f, 22f), 1, 1.2f);

            ref float state = ref NPC.ai[1];
            ref float t = ref NPC.ai[2];
            int tick = (int)t;
            Timer++;

            switch ((int)state)
            {
                case 0:     // circles you, throwing rings of slow bolts that speed up
                    MoveTo(player.Center + (Timer * 0.03f).ToRotationVector2() * 320f, speed, 0.08f);
                    if (tick == 30 || tick == 70 || tick == 110)
                        Ring(rage ? 16 : 10, tick * 0.05f, rage ? 4.5f : 3.5f, 1f);
                    break;

                case 1:     // three dashes at you
                    if (tick % 50 < 25)
                    {
                        Vector2 away = (NPC.Center - player.Center).SafeNormalize(Vector2.UnitX);
                        MoveTo(player.Center + away * 420f, speed * 1.2f, 0.12f);
                        if (!Main.dedServ && Main.rand.NextBool(2))
                            Puff(NPC.Center + Main.rand.NextVector2Circular(30f, 30f), 1, 1.6f);
                    }
                    else if (tick % 50 == 25)
                    {
                        NPC.velocity = NPC.DirectionTo(player.Center) * (rage ? 20f : 16f);
                        SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                    }
                    else
                        NPC.velocity *= 0.96f;
                    break;

                case 2:     // hangs above you and rains bolts
                    MoveTo(player.Center + new Vector2((float)Math.Sin(Timer * 0.05f) * 300f, -380f), speed, 0.06f);
                    if (tick % (rage ? 5 : 8) == 0)
                        Shoot(player.Center + new Vector2(Main.rand.NextFloat(-600f, 600f), -650f),
                            new Vector2(Main.rand.NextFloat(-1f, 1f), 6.5f), 0f, Main.rand.NextFloat());
                    break;

                case 3:     // aimed fans of bolts
                    MoveTo(player.Center + (-Timer * 0.02f).ToRotationVector2() * 360f, speed, 0.08f);
                    if (tick == 30 || tick == 60 || tick == 90)
                    {
                        int n = rage ? 7 : 5;
                        Vector2 aim = NPC.DirectionTo(player.Center);
                        for (int k = 0; k < n; k++)
                            Shoot(NPC.Center, aim.RotatedBy((k - (n - 1) / 2f) * 0.18f) * 9f, 0f, k / (float)n);
                    }
                    break;

                default:    // warps next to you, then bursts
                    if (tick == 0)
                    {
                        Puff(NPC.Center, 30, 2f);
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            NPC.Center = player.Center + Main.rand.NextVector2CircularEdge(380f, 380f);
                            NPC.velocity = Vector2.Zero;
                            NPC.netUpdate = true;
                        }
                        SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                    }
                    else if (tick == 20)
                        Ring(rage ? 18 : 12, Main.rand.NextFloat(MathHelper.TwoPi), 4f, 1f);
                    NPC.velocity *= 0.9f;
                    break;
            }

            t++;
            if (t >= Lengths[(int)state % Lengths.Length])
            {
                t = 0;
                state = ((int)state + 1) % Lengths.Length;
                NPC.netUpdate = true;
            }
        }

        private void MoveTo(Vector2 goal, float speed, float blend)
        {
            Vector2 to = goal - NPC.Center;
            float len = to.Length();
            Vector2 want = len < 1f ? Vector2.Zero : to / len * Math.Min(speed, len * 0.15f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, blend);
        }

        private int ShotDamage => Math.Max(1, (int)(baseDamage * DamageScale * HostileScale));

        private void Shoot(Vector2 position, Vector2 velocity, float mode, float hue)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            Projectile.NewProjectile(NPC.GetSource_FromAI(), position, velocity,
                ModContent.ProjectileType<ChaosBolt>(), ShotDamage, 2f, Main.myPlayer, mode, hue);
        }

        private void Ring(int count, float offset, float speed, float mode)
        {
            SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
            for (int k = 0; k < count; k++)
                Shoot(NPC.Center, (offset + MathHelper.TwoPi * k / count).ToRotationVector2() * speed, mode, k / (float)count);
        }

        private static void Puff(Vector2 position, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                Color c = Main.hslToRgb(Main.rand.NextFloat(), 1f, 0.6f);
                Dust d = Dust.NewDustPerfect(position, 267, Main.rand.NextVector2Circular(3f, 3f), 0, c, scale);
                d.noGravity = true;
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < 4; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Blood);

            // the killing blow starts the finale: for you alone, or for everyone in a group
            if (NPC.life <= 0)
            {
                bool group = ActivePlayers() > 1;
                if (group || (int)NPC.ai[3] - 1 == Main.myPlayer)
                    Main.LocalPlayer.GetModPlayer<ScribePlayer>().DefeatedSelf(NPC.Center, group);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Player player = Original;
            if (NPC.IsABestiaryIconDummy || player == null) return false;

            // in multiplayer it flashes between everyone, one after another
            int count = ActivePlayers();
            if (count > 1)
            {
                int pick = (int)(NPC.ai[0] / FlashTicks) % count;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    if (!Main.player[i].active) continue;
                    if (pick-- == 0)
                    {
                        player = Main.player[i];
                        break;
                    }
                }
            }

            mirror ??= new Player();
            mirror.CopyVisuals(player);
            for (int i = 0; i < mirror.armor.Length; i++) mirror.armor[i] = player.armor[i];
            for (int i = 0; i < mirror.dye.Length; i++) mirror.dye[i] = player.dye[i];
            mirror.position = NPC.Bottom - new Vector2(mirror.width / 2f, mirror.height);
            mirror.velocity = NPC.velocity;
            mirror.direction = NPC.direction;
            mirror.ResetEffects();
            mirror.ResetVisibleAccessories();
            mirror.UpdateDyes();
            mirror.DisplayDollUpdate();
            mirror.PlayerFrame();
            Main.PlayerRenderer.DrawPlayer(Main.Camera, mirror, mirror.position, 0f, Vector2.Zero);
            return false;
        }
    }
}
