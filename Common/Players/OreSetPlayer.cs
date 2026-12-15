using Terraria.ModLoader;

namespace ScriptureMod.Common.Players
{
    /// <summary>Holds the flags that armor set bonuses switch on for one frame.</summary>
    public class OreSetPlayer : ModPlayer
    {
        /// <summary>Aquavite set: +2 life per second.</summary>
        public bool LivingWater;

        public override void ResetEffects() => LivingWater = false;

        public override void UpdateLifeRegen()
        {
            if (LivingWater) Player.lifeRegen += 4;
        }
    }
}
