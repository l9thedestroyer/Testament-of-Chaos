using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;
using ScriptureMod.Content.Items.Boss;
using ScriptureMod.Content.Items.Materials;
using ScriptureMod.Content.Projectiles.Bosses;

namespace ScriptureMod.Content.NPCs.Bosses
{
    /// <summary>
    /// The shared half of Metatron and Samael. When one dies the survivor takes its power:
    /// ai[0] timer, ai[1] attack number, ai[2] 1 once enraged.
    /// </summary>
    public abstract class TwinScribe : ModNPC
    {
        // ---------------------------------------------------------------- tuning
        protected const int BaseLife = 7000;        // each; the game raises this in Expert and Master
        private const float SurvivorHeal = 0.25f;   // share of life the survivor gets back

        protected ref float Timer => ref NPC.ai[0];
        protected ref float Attack => ref NPC.ai[1];
        public bool Enraged => NPC.ai[2] == 1f;
        protected bool Server => Main.netMode != NetmodeID.MultiplayerClient;

        public abstract int Partner { get; }

        public override void SetStaticDefaults()
        {
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
        }

        protected void BaseDefaults()
        {
            NPC.lifeMax = BaseLife;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.npcSlots = 6f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.lavaImmune = true;
            NPC.value = Item.buyPrice(gold: 4);
            Music = MusicID.Boss3;
        }

        protected NPC FindPartner()
        {
            int index = NPC.FindFirstNPC(Partner);
            return index >= 0 ? Main.npc[index] : null;
        }

        public override void AI()
        {
            NPC.TargetClosest(false);
            Player player = Main.player[NPC.target];
            if (!player.active || player.dead || NPC.Distance(player.Center) > 6000f)
            {
                NPC.velocity.Y -= 0.5f;
                NPC.EncourageDespawn(10);
                return;
            }

            // the server notices the other twin has fallen; give the pair a second to both arrive first
            if (Server && !Enraged && NPC.localAI[0]++ > 60f && !NPC.AnyNPCs(Partner))
            {
                NPC.ai[2] = 1f;
                Timer = 0f;
                Attack = 0f;
                NPC.life = Math.Min(NPC.lifeMax, NPC.life + (int)(NPC.lifeMax * SurvivorHeal));
                NPC.netUpdate = true;
            }
            if (Enraged && NPC.localAI[1] == 0f)
            {
                NPC.localAI[1] = 1f;
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            }

            NPC.spriteDirection = NPC.direction = player.Center.X > NPC.Center.X ? 1 : -1;
            Timer++;
            Fight(player);
        }

        protected abstract void Fight(Player player);

        protected void Shoot(Vector2 at, Vector2 velocity, int type, int damage, float ai0 = 0f, float ai1 = 0f)
        {
            if (Server)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), at, velocity, type, damage, 2f, Main.myPlayer, ai0, ai1);
        }

        protected void Next(int attacks)
        {
            Timer = 0f;
            Attack = (Attack + 1f) % attacks;
            NPC.netUpdate = true;
        }

        // ---------------------------------------------------------------- drops
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            // only whichever twin falls last drops anything
            var last = new LeadingConditionRule(new LastScribe(Partner));
            last.OnSuccess(ItemDropRule.Common(ModContent.ItemType<ShatteredSeal>()));
            last.OnSuccess(ItemDropRule.Common(ModContent.ItemType<UnwrittenPage>()));
            last.OnSuccess(ItemDropRule.Common(ModContent.ItemType<QuillOfDualities>()));
            npcLoot.Add(last);
        }

        private class LastScribe : IItemDropRuleCondition
        {
            private readonly int partner;
            public LastScribe(int partner) => this.partner = partner;
            public bool CanDrop(DropAttemptInfo info) => !NPC.AnyNPCs(partner);
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => "Dropped by the last Scribe standing";
        }

        public override void OnKill()
        {
            if (!NPC.AnyNPCs(Partner))
                NPC.SetEventFlagCleared(ref DownedBosses.Scribes, -1);
        }

        // ---------------------------------------------------------------- drawing
        protected abstract Color WingTint { get; }
        protected virtual int WingPairs => 1;

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (NPC.IsABestiaryIconDummy) return true;

            Texture2D body = TextureAssets.Npc[Type].Value;
            Texture2D wing = ModContent.Request<Texture2D>(Texture + "_Wing").Value;
            Vector2 at = NPC.Center - screenPos;
            Color lit = Color.Lerp(drawColor, Color.White, Enraged ? 0.9f : 0.55f);

            // wings fanned from the shoulders
            for (int pair = 0; pair < WingPairs; pair++)
            {
                float beat = (float)Math.Sin(Main.GameUpdateCount / 14f - pair * 0.7f) * 0.18f;
                float angle = -0.65f + pair * 0.62f + beat;
                Color c = Color.Lerp(lit, WingTint, pair * 0.2f);
                spriteBatch.Draw(wing, at + new Vector2(14f, -26f + pair * 10f), null, c, angle,
                    new Vector2(4f, wing.Height / 2f), 1f - pair * 0.1f, SpriteEffects.None, 0f);
                spriteBatch.Draw(wing, at + new Vector2(-14f, -26f + pair * 10f), null, c, -angle,
                    new Vector2(wing.Width - 4f, wing.Height / 2f), 1f - pair * 0.1f, SpriteEffects.FlipHorizontally, 0f);
            }

            spriteBatch.Draw(body, at, null, lit, NPC.velocity.X * 0.01f, body.Size() / 2f, 1f,
                NPC.spriteDirection > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0f);
            return false;
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            int count = NPC.life <= 0 ? 80 : 3;
            for (int i = 0; i < count; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.TintableDustLighted,
                    Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, 5f), 0, WingTint, 1.5f);
        }
    }

    /// <summary>
    /// Records every righteous deed. Stays high, rains script and heals Samael. Alone, fills the sky with light.
    /// </summary>
    [AutoloadBossHead]
    public class Metatron : TwinScribe
    {
        private const int GlyphDamage = 17;         // hostile projectile damage is doubled by the game
        private const int LightDamage = 19;
        private const int HealPerSecond = 160;      // for three seconds each time

        public override int Partner => ModContent.NPCType<Samael>();
        protected override Color WingTint => new(255, 226, 140);
        protected override int WingPairs => 3;

        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Metatron, Scribe of Life");

        public override void SetDefaults()
        {
            BaseDefaults();
            NPC.width = 56;
            NPC.height = 100;
            NPC.damage = 34;
            NPC.defense = 12;
            NPC.HitSound = SoundID.NPCHit5;
            NPC.DeathSound = SoundID.NPCDeath7;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) =>
            bestiaryEntry.Info.Add(new FlavorTextBestiaryInfoElement(
                "He records every righteous deed in the Book of Life. Human free will broke his quill: " +
                "what he cannot categorize, he must erase."));

        protected override void Fight(Player player)
        {
            Lighting.AddLight(NPC.Center, 1.2f, 1.1f, 0.8f);

            Vector2 goal = player.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount / 90f) * 320f, -330f);
            Vector2 move = (goal - NPC.Center) / 30f;
            if (move.Length() > 11f) move = Vector2.Normalize(move) * 11f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, move, 0.07f);

            if (Enraged) { Radiance(player); return; }

            int glyph = ModContent.ProjectileType<ScribeGlyph>();
            switch ((int)Attack)
            {
                case 0:     // rows of script falling, with a gap to stand in
                    if (Timer % 55 == 20)
                    {
                        int gap = Main.rand.Next(-4, 5);
                        for (int i = -7; i <= 7; i++)
                            if (Math.Abs(i - gap) > 1)
                                Shoot(player.Center + new Vector2(i * 72f, -560f), new Vector2(0f, 5.5f), glyph, GlyphDamage);
                        SoundEngine.PlaySound(SoundID.Item9, NPC.Center);
                    }
                    if (Timer >= 220) Next(3);
                    break;

                case 1:     // fans of script aimed at you
                    if (Timer % 45 == 30)
                    {
                        Vector2 aim = NPC.DirectionTo(player.Center) * 7.5f;
                        for (int i = -2; i <= 2; i++)
                            Shoot(NPC.Center, aim.RotatedBy(i * 0.22f), glyph, GlyphDamage);
                        SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                    }
                    if (Timer >= 200) Next(3);
                    break;

                default:    // writes Samael's name back into the Book of Life
                    NPC partner = FindPartner();
                    if (partner == null || partner.life >= partner.lifeMax) { Next(3); break; }
                    for (int i = 0; i < 3; i++)
                    {
                        Dust d = Dust.NewDustPerfect(Vector2.Lerp(NPC.Center, partner.Center, Main.rand.NextFloat()),
                            DustID.GoldFlame, Vector2.Zero, 0, default, 1.5f);
                        d.noGravity = true;
                    }
                    if (Server && Timer % 30 == 0)
                    {
                        int heal = Math.Min(HealPerSecond / 2, partner.lifeMax - partner.life);
                        partner.life += heal;
                        partner.HealEffect(heal);
                        partner.netUpdate = true;
                    }
                    if (Timer >= 180) Next(3);
                    break;
            }
        }

        /// <summary>Spirals of light, then closing rings with a way through.</summary>
        private void Radiance(Player player)
        {
            int orb = ModContent.ProjectileType<ScribeLight>();
            if (Timer < 60) return;                                 // a moment's warning

            if (Attack == 0f)
            {
                if (Timer % 6 == 0)
                    for (int arm = 0; arm < 4; arm++)
                        Shoot(NPC.Center, (Timer * 0.045f + arm * MathHelper.PiOver2).ToRotationVector2() * 4.6f, orb, LightDamage);
                if (Timer >= 360) Next(2);
            }
            else
            {
                if (Timer % 70 == 0)
                {
                    int gap = Main.rand.Next(20);
                    for (int i = 0; i < 20; i++)
                    {
                        if (i == gap || i == (gap + 1) % 20 || i == (gap + 2) % 20) continue;
                        Vector2 off = (MathHelper.TwoPi * i / 20f).ToRotationVector2();
                        Shoot(player.Center + off * 520f, -off * 3.6f, orb, LightDamage);
                    }
                    SoundEngine.PlaySound(SoundID.Item29, player.Center);
                }
                if (Timer >= 360) Next(2);
            }
        }
    }

    /// <summary>
    /// Records every sin. Rushes you, throws quill scythes and dashes through walls. Alone, far worse.
    /// </summary>
    [AutoloadBossHead]
    public class Samael : TwinScribe
    {
        private const int ScytheDamage = 19;

        public override int Partner => ModContent.NPCType<Metatron>();
        protected override Color WingTint => new(190, 30, 34);

        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Samael, Scribe of Death");

        public override void SetDefaults()
        {
            BaseDefaults();
            NPC.width = 56;
            NPC.height = 100;
            NPC.damage = 46;
            NPC.defense = 14;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath6;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) =>
            bestiaryEntry.Info.Add(new FlavorTextBestiaryInfoElement(
                "He records every sin in the Book of Death. Your chaos would not fit on any page, so he means to strike your name out."));

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            if (Enraged) target.AddBuff(BuffID.Bleeding, 600);
        }

        protected override void Fight(Player player)
        {
            Lighting.AddLight(NPC.Center, 0.7f, 0.1f, 0.1f);
            int scythe = ModContent.ProjectileType<QuillScythe>();

            if (Attack == 0f)
            {
                // wind up, then dash clean through anything in the way
                int windUp = Enraged ? 24 : 45, dash = 26, one = windUp + dash;
                int t = (int)Timer % one;
                if (t < windUp)
                {
                    Vector2 side = player.Center + new Vector2(-NPC.direction * 340f, -40f);
                    NPC.velocity = Vector2.Lerp(NPC.velocity, (side - NPC.Center) / 14f, 0.12f);
                    if (t > windUp - 15)
                        Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.RedTorch, 0f, 0f, 0, default, 2f);
                }
                else if (t == windUp)
                {
                    NPC.velocity = NPC.DirectionTo(player.Center) * (Enraged ? 24f : 18f);
                    NPC.netUpdate = true;
                    SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
                    if (Enraged)
                        for (int i = -1; i <= 1; i += 2)
                            Shoot(NPC.Center, NPC.velocity.SafeNormalize(Vector2.UnitY).RotatedBy(i * 0.6f) * 9f,
                                scythe, ScytheDamage, NPC.whoAmI, Enraged ? 1f : 0f);
                }
                if (Timer >= one * (Enraged ? 5 : 3)) Next(2);
            }
            else
            {
                Vector2 goal = player.Center + new Vector2(-NPC.direction * 250f, -90f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (goal - NPC.Center) / 25f, 0.1f);
                int every = Enraged ? 24 : 48;
                if (Timer % every == every / 2)
                {
                    Vector2 aim = NPC.DirectionTo(player.Center) * (Enraged ? 14f : 11f);
                    Shoot(NPC.Center, aim.RotatedBy(Main.rand.NextFloat(-0.2f, 0.2f)), scythe, ScytheDamage, NPC.whoAmI,
                        Enraged ? 1f : 0f);
                    SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
                }
                if (Timer >= 190) Next(2);
            }
        }
    }

    /// <summary>A lone Metatron blinds with light; a lone Samael puts out the world.</summary>
    public class ScribeArena : ModSystem
    {
        private float bright, dark;

        public override void PostUpdateEverything()
        {
            bool light = Enraged(ModContent.NPCType<Metatron>()), shade = Enraged(ModContent.NPCType<Samael>());
            // eased in and out, so nothing flashes
            bright = MathHelper.Clamp(bright + (light ? 0.01f : -0.02f), 0f, 1f);
            dark = MathHelper.Clamp(dark + (shade ? 0.01f : -0.02f), 0f, 1f);
        }

        private static bool Enraged(int type)
        {
            int index = NPC.FindFirstNPC(type);
            return index >= 0 && Main.npc[index].ai[2] == 1f;
        }

        public override void ModifyLightingBrightness(ref float scale) => scale *= 1f + 0.2f * bright - 0.22f * dark;

        public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
        {
            if (bright > 0f)
            {
                tileColor = Color.Lerp(tileColor, Color.White, bright);
                backgroundColor = Color.Lerp(backgroundColor, new Color(255, 250, 225), bright * 0.9f);
            }
            if (dark > 0f)
            {
                tileColor = Color.Lerp(tileColor, new Color(30, 8, 12), dark * 0.85f);
                backgroundColor = Color.Lerp(backgroundColor, new Color(14, 0, 4), dark * 0.92f);
            }
        }
    }
}
