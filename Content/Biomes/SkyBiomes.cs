using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Biomes
{
    /// <summary>The capital, Zion. Active when enough Zion blocks are near the player.</summary>
    public class ZionBiome : ModBiome
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
        public override ModSurfaceBackgroundStyle SurfaceBackgroundStyle =>
            ModContent.GetInstance<ZionBackground>();
        public override int Music => MusicID.Space;

        public override bool IsBiomeActive(Player player) =>
            ModContent.GetInstance<SkyTileCounts>().ZionTiles >= SkyTileCounts.Threshold;
    }

    /// <summary>Every sky city other than the capital shares this biome.</summary>
    public class SkyCityBiome : ModBiome
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
        public override ModSurfaceBackgroundStyle SurfaceBackgroundStyle =>
            ModContent.GetInstance<SkyCityBackground>();
        public override int Music => MusicID.Space;

        public override bool IsBiomeActive(Player player) =>
            ModContent.GetInstance<SkyTileCounts>().CityTiles >= SkyTileCounts.Threshold;
    }
}
