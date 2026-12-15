using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ScriptureMod.Content.Items.Materials;
using ScriptureMod.Content.NPCs.Bosses;

namespace ScriptureMod.Common.Players
{
    /// <summary>
    /// Which fire the Quill burns with next, and the price of beating yourself: when your Human Self falls, chaos
    /// bursts out of it, the screen goes black ("Your chaos is released"), the words fade and you die as they do,
    /// and when you respawn you are holding its soul. In a group, everyone sees it and everyone dies as the words
    /// fade, but only whoever landed the last hit gets the soul.
    /// </summary>
    public class ScribePlayer : ModPlayer
    {
        // finale timeline, in ticks since the Human Self fell
        private const int EffectEnd = 100;      // chaos effect, then the screen fades to black
        private const int BlackFull = 160;
        private const int TextIn = 170;
        private const int FadeStart = 330;      // the text and the black start to fade, and you die as they do
        private const int FadeLen = 40;

        public bool NextHitHoly = true;
        private int owedSouls;      // saved, so a Chaos Soul can't be lost by dying or quitting

        // finale state, read by ChaosFinale to draw the screen
        public int FinaleTick = -1;
        public bool Group;              // several players were in the fight: the words say "your group's chaos"
        private bool killer;            // you landed the killing blow (or fought it alone): you get the soul
        public float FlashAlpha, BlackAlpha, TextAlpha;
        private bool killed;
        private Vector2 chaosPos;

        /// <summary>
        /// The Human Self has fallen. Alone, it was your own and you pay for it. In a group everyone sees its chaos
        /// released and everyone dies as the black screen fades, but only whoever landed the killing blow
        /// gets the soul (see OnHitNPC).
        /// </summary>
        public void DefeatedSelf(Vector2 where, bool group)
        {
            if (FinaleTick >= 0) return;
            FinaleTick = 0;
            killed = false;
            Group = group;
            chaosPos = where;
            if (!group) ClaimKill();
        }

        private void ClaimKill()
        {
            if (killer) return;
            killer = true;
            owedSouls++;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.type == ModContent.NPCType<HumanSelf>() && target.life <= 0)
                ClaimKill();
        }

        private static Color Rainbow(float hue) => Main.hslToRgb(hue % 1f, 1f, 0.6f);

        private void ChaosEffects(int t)
        {
            Vector2 c = chaosPos;
            if (t == 1)
            {
                SoundEngine.PlaySound(SoundID.Roar, c);
                SoundEngine.PlaySound(SoundID.Item14, c);
            }
            if (t % 4 == 0)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(c, Main.rand.NextVector2Unit(), 8f, 12f, 8, 2000f, "ScriptureChaos"));

            // a fountain of colours...
            int sparks = t < 30 ? 14 : 5;
            for (int i = 0; i < sparks; i++)
            {
                Vector2 v = Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 14f);
                Dust d = Dust.NewDustPerfect(c, 267, v, 0, Rainbow(Main.rand.NextFloat()), 1.8f);
                d.noGravity = true;
            }

            // ...and rings that keep spreading outwards
            if (t % 12 == 1)
            {
                const int n = 48;
                for (int j = 0; j < n; j++)
                {
                    Vector2 v = (MathHelper.TwoPi * j / n).ToRotationVector2() * (6f + t * 0.15f);
                    Dust d = Dust.NewDustPerfect(c, 267, v, 0, Rainbow(j / (float)n + t * 0.02f), 2f);
                    d.noGravity = true;
                }
            }
            Lighting.AddLight(c, 1.2f, 1.2f, 1.2f);
        }

        /// <summary>Runs every tick from ChaosFinale, also while you are dead.</summary>
        public void StepFinale()
        {
            if (FinaleTick < 0) return;
            FinaleTick++;
            int t = FinaleTick;

            if (t < FadeStart)
            {
                if (t < EffectEnd) ChaosEffects(t);
                FlashAlpha = t < 20 ? 0.9f * (1f - t / 20f) : 0f;
                BlackAlpha = MathHelper.Clamp((t - EffectEnd) / (float)(BlackFull - EffectEnd), 0f, 1f);
                TextAlpha = MathHelper.Clamp((t - TextIn) / 40f, 0f, 1f);
                return;
            }

            // the words fade out and the screen clears, and as it does you die, so you see yourself die.
            // In a group this runs on every player's own client, so everyone who was there dies together.
            if (!killed)
            {
                killed = true;
                if (!Player.dead)
                {
                    // never delete a Hardcore character over this
                    if (Player.difficulty == PlayerDifficultyID.Hardcore)
                    {
                        Player.statLife = 1;
                        Main.NewText(killer ? "You barely survive yourself." : "You barely survive the chaos.", 220, 90, 90);
                    }
                    else
                    {
                        string how = killer ? " could not live without themselves."
                                            : " was consumed by the released chaos.";
                        Player.KillMe(PlayerDeathReason.ByCustomReason(NetworkText.FromLiteral(Player.name + how)), 9999.0, 0);
                    }
                }
            }

            FlashAlpha = 0f;
            float fade = (t - FadeStart) / (float)FadeLen;
            BlackAlpha = TextAlpha = 1f - MathHelper.Clamp(fade, 0f, 1f);
            if (fade >= 1f)
            {
                FinaleTick = -1;
                killed = false;
                killer = false;
                BlackAlpha = TextAlpha = 0f;
            }
        }

        private void GiveSouls()
        {
            while (owedSouls > 0)
            {
                owedSouls--;
                Player.QuickSpawnItem(Player.GetSource_Misc("ChaosSoul"), ModContent.ItemType<ChaosSoul>());
            }
        }

        // only runs while alive
        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer) return;

            // This only runs while you are alive, so after the death it is the moment you respawn.
            // Also covers a soul still owed from before (for example you quit during the finale).
            if (FinaleTick < 0 || killed) GiveSouls();
        }

        public override void SaveData(TagCompound tag)
        {
            if (owedSouls > 0) tag["owedChaosSouls"] = owedSouls;
        }

        public override void LoadData(TagCompound tag) => owedSouls = tag.GetInt("owedChaosSouls");
    }
}
