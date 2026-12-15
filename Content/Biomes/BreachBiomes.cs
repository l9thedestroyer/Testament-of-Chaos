using System;
using Terraria;
using Terraria.ModLoader;
using ScriptureMod.Content.Tiles.Breach;

namespace ScriptureMod.Content.Biomes
{
    public class BreachTileCounts : ModSystem
    {
        public int Fallen, Hell;

        public override void TileCountsAvailable(ReadOnlySpan<int> tileCounts)
        {
            Fallen = tileCounts[ModContent.TileType<FallenMarble>()] + tileCounts[ModContent.TileType<FallenGold>()];
            Hell = tileCounts[ModContent.TileType<ScorchedRock>()] + tileCounts[ModContent.TileType<BreachEmber>()];
        }
    }

    /// <summary>Part of Heaven that fell out of the sky.</summary>
    public class FallenCity : ModBiome
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
        public override ModSurfaceBackgroundStyle SurfaceBackgroundStyle => ModContent.GetInstance<FallenBackground>();
        public override ModUndergroundBackgroundStyle UndergroundBackgroundStyle => ModContent.GetInstance<FallenUnderground>();
        public override bool IsBiomeActive(Player player) => ModContent.GetInstance<BreachTileCounts>().Fallen > 200;
    }

    /// <summary>Hell breaking through into the overworld.</summary>
    public class Hellbreach : ModBiome
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
        public override ModSurfaceBackgroundStyle SurfaceBackgroundStyle => ModContent.GetInstance<BreachBackground>();
        public override ModUndergroundBackgroundStyle UndergroundBackgroundStyle => ModContent.GetInstance<BreachUnderground>();
        public override bool IsBiomeActive(Player player) => ModContent.GetInstance<BreachTileCounts>().Hell > 200;
    }
}
