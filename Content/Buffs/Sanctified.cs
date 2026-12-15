using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Buffs
{
    /// <summary>
    /// Granted for ten minutes by the Fountain of Ambrosia. A broad boost to everything.
    /// Tuning numbers are at the top.
    /// </summary>
    public class Sanctified : ModBuff
    {
        public const int Duration = 10 * 60 * 60;       // ten minutes, in ticks

        public const float Damage = 0.20f;               // all damage
        public const int Crit = 12;                      // all crit chance, in %
        public const float AttackSpeed = 0.10f;
        public const int Defense = 12;
        public const float DamageReduction = 0.10f;
        public const int BonusLife = 60;
        public const int BonusMana = 60;
        public const int LifeRegen = 6;                  // in half-hearts per second
        public const int ManaRegen = 30;
        public const float MoveSpeed = 0.20f;
        public const float MiningSpeed = 0.15f;          // % faster

        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = false;
            Main.buffNoSave[Type] = false;               // survives leaving and re-entering the world
            Main.buffNoTimeDisplay[Type] = false;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            tip = "Blessed by ambrosia: greatly increased damage, crit, defense, life, mana, regeneration and speed";
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.GetDamage(DamageClass.Generic) += Damage;
            player.GetCritChance(DamageClass.Generic) += Crit;
            player.GetAttackSpeed(DamageClass.Generic) += AttackSpeed;
            player.statDefense += Defense;
            player.endurance += DamageReduction;
            player.statLifeMax2 += BonusLife;
            player.statManaMax2 += BonusMana;
            player.lifeRegen += LifeRegen;
            player.manaRegenBonus += ManaRegen;
            player.moveSpeed += MoveSpeed;
            player.pickSpeed -= MiningSpeed;
            player.maxMinions += 1;

            if (Main.netMode != NetmodeID.Server)
            {
                Lighting.AddLight(player.Center, 0.9f, 0.75f, 0.35f);
                if (Main.rand.NextBool(14))
                {
                    Dust d = Dust.NewDustDirect(player.position, player.width, player.height, DustID.GoldFlame, 0f, -1.5f, 0, default, 1.1f);
                    d.noGravity = true;
                    d.velocity *= 0.4f;
                }
            }
        }
    }
}
