using System;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Layout for tall worlds (made with Advanced World Gen): the top 35% is Heaven,
    /// the bottom 35% is Hell, and the 30% in between is normal terrain.
    /// Smaller worlds keep the old layout.
    /// </summary>
    public static class WorldLayout
    {
        public const double HeavenFraction = 0.35;
        public const double HellFraction = 0.35;

        /// <summary>Below this height there is not enough room left for normal terrain.</summary>
        public const int MinTallHeight = 4000;

        public static bool IsTall => Main.maxTilesY >= MinTallHeight;
        public static int HeavenBottom => (int)(Main.maxTilesY * HeavenFraction);   // 1575 at 4500
        public static int HellDepth => IsTall ? (int)(Main.maxTilesY * HellFraction) : 380;
        public static int HellTop => Main.maxTilesY - HellDepth;                    // 2925 at 4500

        /// <summary>
        /// Runs straight after the vanilla Terrain pass, while the world is still only dirt and stone,
        /// and rebuilds every column so the land sits between Heaven and Hell.
        /// </summary>
        public static void ReshapeTerrain(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Placing the land between Heaven and Hell";

            int w = Main.maxTilesX, h = Main.maxTilesY;
            var surface = new int[w];
            var stone = new int[w];
            int min = h, max = 0;

            // read the vanilla shape before overwriting it
            for (int x = 0; x < w; x++)
            {
                int y = 0;
                while (y < h - 1 && !Main.tile[x, y].HasTile) y++;
                surface[x] = y;
                min = Math.Min(min, y);
                max = Math.Max(max, y);

                while (y < h - 1 && !(Main.tile[x, y].HasTile && Main.tile[x, y].TileType == TileID.Stone)) y++;
                stone[x] = y;
            }

            const int MaxRelief = 250;
            double squash = Math.Min(1.0, MaxRelief / (double)Math.Max(1, max - min));
            int highest = HeavenBottom + 60;                          // tallest mountain peak
            int lowest = highest + (int)((max - min) * squash);       // deepest valley
            int worldSurface = lowest + 40;
            int rockLayer = worldSurface + 300;
            double oldRock = Main.rockLayer;

            for (int x = 0; x < w; x++)
            {
                int top = highest + (int)((surface[x] - min) * squash);
                int rock = rockLayer + Math.Clamp((int)(stone[x] - oldRock), -40, 40);

                for (int y = 0; y < h; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.HasTile = y >= top;
                    if (y >= top) t.TileType = y < rock ? TileID.Dirt : TileID.Stone;
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                }
                if (x % 100 == 0) progress.Set((float)x / w);
            }

            // tell every later pass where the layers are now
            Main.worldSurface = worldSurface;
            Main.rockLayer = rockLayer;
            GenVars.worldSurface = worldSurface - 25;
            GenVars.worldSurfaceLow = highest;
            GenVars.worldSurfaceHigh = lowest;
            GenVars.rockLayer = rockLayer;
            GenVars.rockLayerLow = rockLayer - 40;
            GenVars.rockLayerHigh = rockLayer + 40;
            GenVars.waterLine = (rockLayer + HellTop) / 2;
            GenVars.lavaLine = GenVars.waterLine + 60;
        }

        /// <summary>
        /// Runs a vanilla pass with the world height temporarily cut off at Hell, so its
        /// depth calculations place the structure higher up.
        /// </summary>
        public static GenPass KeepAboveHell(GenPass original) =>
            new PassLegacy(original.Name, (progress, config) =>
            {
                int height = Main.maxTilesY;
                int limit = HellTop;
                try
                {
                    Main.maxTilesY = limit;
                    original.Apply(progress, config);
                }
                finally
                {
                    Main.maxTilesY = height;
                }
            }, (float)original.Weight);

        /// <summary>Later vanilla passes treat upper Hell as caves, so remove any water they left there.</summary>
        public static void DrainHell(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Drying out the Pit";
            for (int x = 0; x < Main.maxTilesX; x++)
                for (int y = HellTop; y < Main.maxTilesY; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.LiquidAmount > 0 && t.LiquidType == LiquidID.Water)
                        t.LiquidAmount = 0;
                }
        }

        public static bool InUpperHell(int tileY) =>
            IsTall && tileY >= HellTop && tileY <= Main.maxTilesY - 200;
    }

    /// <summary>Vanilla only counts the bottom 200 tiles as the Underworld; extend that to all of Hell.</summary>
    public class HellZonePlayer : ModPlayer
    {
        public override void PreUpdateBuffs()
        {
            if (WorldLayout.InUpperHell((int)(Player.Center.Y / 16f)))
                Player.ZoneUnderworldHeight = true;
        }
    }
}
