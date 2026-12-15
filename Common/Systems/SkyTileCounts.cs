using System;
using Terraria.ModLoader;
using ScriptureMod.Content.Tiles;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Counts nearby sky-city blocks so the two biomes know when the player is inside one.</summary>
    public class SkyTileCounts : ModSystem
    {
        public const int Threshold = 150;

        public int ZionTiles;
        public int CityTiles;

        public override void ResetNearbyTileEffects()
        {
            ZionTiles = 0;
            CityTiles = 0;
        }

        public override void TileCountsAvailable(ReadOnlySpan<int> tileCounts)
        {
            ZionTiles = tileCounts[ModContent.TileType<ZionCloud>()]
                      + tileCounts[ModContent.TileType<ZionStone>()]
                      + tileCounts[ModContent.TileType<ZionMarble>()]
                      + tileCounts[ModContent.TileType<ZionGold>()];

            CityTiles = tileCounts[ModContent.TileType<CityCloud>()]
                      + tileCounts[ModContent.TileType<CityStone>()]
                      + tileCounts[ModContent.TileType<CityBrick>()]
                      + tileCounts[ModContent.TileType<CityRoof>()];
        }
    }
}
