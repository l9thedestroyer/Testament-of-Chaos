using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Players;
using ScriptureMod.Content.Items.Ores;

namespace ScriptureMod.Content.Items.Gear
{
    /// <summary>Anything made from one of the ten ores. OreIndex 0-4 are Heaven, 5-9 are Hell.</summary>
    public interface IOreGear { int OreIndex { get; } }

    /// <summary>The pickaxe of an ore. Its tier decides which ore it may break next (see OreGate).</summary>
    public interface IOrePickaxe : IOreGear { }

    /// <summary>
    /// Every number for the ore tools, weapons and armor lives here. Tier tables are indexed by tier - 1.
    /// Each ore's pickaxe is strong enough for the NEXT tier's ore, so progress is:     /// -> tier 1 ores (Fulmenite + Irite) -> tier 1 pickaxe -> tier 2 ores -> ... -> tier 5.
    /// </summary>
    public static class OreData
    {
        public sealed class Info
        {
            public readonly string Name, Theme, Effect, SetText;
            public readonly Color Color;
            public readonly int Buff, BuffTicks, Heal;

            public Info(string name, string theme, Color color, int buff, int buffTicks, int heal, string effect, string setText)
            {
                Name = name; Theme = theme; Color = color; Buff = buff; BuffTicks = buffTicks; Heal = heal;
                Effect = effect; SetText = setText;
            }

            public int Index { get; internal set; }
            public int Tier => Index % 5 + 1;
            public bool Angelic => Index < 5;
        }

        public static readonly Info[] All =
        {
            // ---- Heaven
            new Info("Fulmenite", "Lightning", new Color(255, 226, 58),  BuffID.Electrified, 240, 0, "Shocks enemies with lightning",
                "+15% movement speed, +10% melee speed"),
            new Info("Aquavite",  "Living Water", new Color(42, 154, 232), BuffID.Slow, 240, 1, "Slows enemies and restores 1 life on hit",
                "Living water mends you: +2 life regeneration per second"),
            new Info("Agapite",   "Love", new Color(240, 80, 154),   BuffID.Lovestruck, 300, 2, "Charms enemies and restores 2 life on hit",
                "+40 maximum life"),
            new Info("Sophite",   "Wisdom", new Color(138, 80, 224), BuffID.Ichor, 360, 0, "Exposes enemies, lowering their defense",
                "+60 maximum mana, -20% mana cost, +10% magic damage"),
            new Info("Elpidite",  "Hope", new Color(52, 200, 112),   BuffID.Midas, 480, 3, "Blesses coin drops and restores 3 life on hit",
                "+10% damage, +8% critical strike chance, 5% damage reduction"),
            // ---- Hell
            new Info("Irite",     "Wrath", new Color(255, 42, 26),   BuffID.OnFire, 300, 0, "Sets enemies ablaze",
                "+15% melee damage, +6% melee critical strike chance"),
            new Info("Cindrite",  "Drought", new Color(255, 138, 16), BuffID.ShadowFlame, 240, 0, "Burns enemies with shadow flames",
                "+15% ranged damage, +6% ranged critical strike chance"),
            new Info("Malicite",  "Hatred", new Color(154, 208, 32), BuffID.Venom, 300, 0, "Poisons enemies with venom",
                "+15% magic damage, +6% magic critical strike chance, +40 maximum mana"),
            new Info("Delirite",  "Folly", new Color(224, 32, 208),  BuffID.Confused, 300, 0, "Confuses enemies",
                "+12% critical strike chance, +8% attack speed"),
            new Info("Gloomite",  "Despair", new Color(74, 104, 200), BuffID.CursedInferno, 300, 0, "Curses enemies with cursed flames",
                "+12% damage, 8% damage reduction"),
        };

        static OreData()
        {
            for (int i = 0; i < All.Length; i++) All[i].Index = i;
        }

        // ---------------------------------------------------------------- tier tables (tier 1..5)
        /// <summary>Pickaxe power needed to break each tier's ore (tier 1 also needs Crimtane, see OreGate).</summary>
        public static readonly int[] OreNeeds = { 65, 70, 75, 80, 85 };
        public static readonly float[] MineResist = { 2f, 2.5f, 3f, 3.5f, 4f };
        /// <summary>How common each tier is in the world; the first ores are everywhere, the last are rare.</summary>
        public static readonly float[] VeinWeight = { 1.6f, 1.3f, 1f, 0.8f, 0.65f };
        public static readonly int[] Rarity = { 2, 3, 3, 4, 4 };
        public static readonly int[] Value = { 30, 60, 100, 150, 220 }; // silver per ore used, roughly

        public static readonly int[] PickPower = { 70, 75, 80, 85, 90 };   // each one breaks the next ore
        public static readonly int[] PickDamage = { 10, 12, 14, 16, 18 };
        public static readonly int[] PickTime = { 15, 14, 13, 12, 11 };

        public static readonly int[] AxePower = { 14, 15, 16, 17, 18 };    // x5 = percent shown in game
        public static readonly int[] AxeDamage = { 13, 15, 17, 19, 21 };
        public static readonly int[] AxeTime = { 24, 23, 22, 21, 20 };

        public static readonly int[] HammerPower = { 70, 75, 80, 85, 90 };
        public static readonly int[] HammerDamage = { 18, 21, 24, 27, 30 };
        public static readonly int[] HammerTime = { 26, 24, 22, 20, 18 };

        public static readonly int[] SwordDamage = { 26, 30, 34, 38, 42 };
        public static readonly int[] SwordTime = { 24, 23, 22, 21, 20 };

        public static readonly int[] BowDamage = { 15, 17, 19, 21, 23 };
        public static readonly int[] BowTime = { 26, 25, 24, 23, 22 };
        public static readonly float[] BowSpeed = { 9f, 9.5f, 10f, 10.5f, 11f };

        public static readonly int[] StaffDamage = { 18, 21, 24, 27, 30 };
        public static readonly int[] StaffMana = { 7, 8, 9, 10, 11 };
        public static readonly int[] StaffTime = { 30, 29, 28, 27, 26 };

        public static readonly int[] HelmetDefense = { 4, 5, 6, 7, 8 };
        public static readonly int[] BodyDefense = { 5, 6, 7, 8, 9 };
        public static readonly int[] LegsDefense = { 3, 4, 5, 6, 7 };

        // ---------------------------------------------------------------- helpers
        public static int OreItemType(int index)
        {
            switch (index)
            {
                case 0: return ModContent.ItemType<FulmeniteOre>();
                case 1: return ModContent.ItemType<AquaviteOre>();
                case 2: return ModContent.ItemType<AgapiteOre>();
                case 3: return ModContent.ItemType<SophiteOre>();
                case 4: return ModContent.ItemType<ElpiditeOre>();
                case 5: return ModContent.ItemType<IriteOre>();
                case 6: return ModContent.ItemType<CindriteOre>();
                case 7: return ModContent.ItemType<MaliciteOre>();
                case 8: return ModContent.ItemType<DeliriteOre>();
                default: return ModContent.ItemType<GloomiteOre>();
            }
        }

        /// <summary>The "needs ..." text shown on an ore and when you try to mine it with the wrong tool.</summary>
        public static string Requirement(int tier)
        {
            if (tier <= 1) return "a Deathbringer or Nightmare Pickaxe";
            return "a " + All[tier - 2].Name + " or " + All[tier - 2 + 5].Name + " Pickaxe";
        }

        public static void ApplySet(Player p, int index)
        {
            p.setBonus = All[index].SetText;
            switch (index)
            {
                case 0: p.moveSpeed += 0.15f; p.GetAttackSpeed(DamageClass.Melee) += 0.10f; break;
                case 1: p.GetModPlayer<OreSetPlayer>().LivingWater = true; break;
                case 2: p.statLifeMax2 += 40; break;
                case 3: p.statManaMax2 += 60; p.manaCost -= 0.20f; p.GetDamage(DamageClass.Magic) += 0.10f; break;
                case 4: p.GetDamage(DamageClass.Generic) += 0.10f; p.GetCritChance(DamageClass.Generic) += 8; p.endurance += 0.05f; break;
                case 5: p.GetDamage(DamageClass.Melee) += 0.15f; p.GetCritChance(DamageClass.Melee) += 6; break;
                case 6: p.GetDamage(DamageClass.Ranged) += 0.15f; p.GetCritChance(DamageClass.Ranged) += 6; break;
                case 7: p.GetDamage(DamageClass.Magic) += 0.15f; p.GetCritChance(DamageClass.Magic) += 6; p.statManaMax2 += 40; break;
                case 8: p.GetCritChance(DamageClass.Generic) += 12; p.GetAttackSpeed(DamageClass.Generic) += 0.08f; break;
                default: p.GetDamage(DamageClass.Generic) += 0.12f; p.endurance += 0.08f; break;
            }
        }
    }
}
