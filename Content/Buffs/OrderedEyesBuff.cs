using Terraria;
using Terraria.ModLoader;
using ScriptureMod.Content.Projectiles.Bosses;

namespace ScriptureMod.Content.Buffs
{
    /// <summary>Keeps the Compass of Order's eyes around while any exist.</summary>
    public class OrderedEyesBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.ownedProjectileCounts[ModContent.ProjectileType<OrderedEye>()] > 0)
                player.buffTime[buffIndex] = 18000;
            else
            {
                player.DelBuff(buffIndex);
                buffIndex--;
            }
        }
    }
}
