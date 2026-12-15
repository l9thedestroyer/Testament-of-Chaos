using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Biomes
{
    /// <summary>The Hell city and the Sanctum.</summary>
    public class HellCityBiome : ModBiome
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
        public override int Music => MusicID.Hell;

        public override ModUndergroundBackgroundStyle UndergroundBackgroundStyle =>
            ModContent.GetInstance<HellCityBackground>();

        // the whole of upper Hell is the city, so the backdrop never flickers between districts
        public override bool IsBiomeActive(Player player) =>
            GateSystem.HasGates && WorldLayout.InUpperHell((int)(player.Center.Y / 16f));
    }
}
