using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.Utilities;
using Terraria.WorldBuilding;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Replaces the vanilla Underworld with a taller, wide-open cavern:
    /// high ceiling with stalactites, rolling floor, lava lakes, ash spires,
    /// floating ash isles and hellstone veins. Placeholder tiles (Ash/Hellstone).
    /// </summary>
    public static class ReworkedUnderworld
    {
        private sealed class Wave
        {
            private readonly double[] f = new double[4], a = new double[4], p = new double[4];
            private readonly double norm;

            public Wave(UnifiedRandom r, double baseFreq)
            {
                double sum = 0;
                for (int i = 0; i < 4; i++)
                {
                    f[i] = baseFreq * (1 << i) * (0.8 + r.NextDouble() * 0.4);
                    a[i] = 1.0 / (1 << i);
                    p[i] = r.NextDouble() * MathHelper.TwoPi;
                    sum += a[i];
                }
                norm = sum;
            }

            public double Eval(double x)
            {
                double v = 0;
                for (int i = 0; i < 4; i++) v += a[i] * Math.Sin(x * f[i] + p[i]);
                return v / norm;   // -1..1
            }
        }

        public static void Generate(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Opening the Pit";
            var rand = WorldGen.genRand;

            int w = Main.maxTilesX;
            int top = ScriptureWorldSystem.UnderworldTop;
            int bot = Main.maxTilesY - 6;           // keep a solid floor at the world edge
            int lavaY = bot - 30;

            // taller Hell = bigger spikes and more isles (1.0 at the old 380 depth)
            double tall = Math.Max(1.0, ScriptureWorldSystem.UnderworldDepth / 380.0);
            double reach = Math.Sqrt(tall);

            var ceilW = new Wave(rand, 0.012);
            var floorW = new Wave(rand, 0.009);
            var ceil = new int[w];
            var floor = new int[w];
            for (int x = 0; x < w; x++)
            {
                // tall worlds have no ash ceiling: Hell's barrier is the roof, so you can enter anywhere
                ceil[x] = WorldLayout.IsTall ? top + 4 : top + 22 + (int)(ceilW.Eval(x) * 14);
                floor[x] = Math.Min(bot - 3, bot - 35 + (int)(floorW.Eval(x) * 30));
            }

            // chests from anything that strayed this deep are about to be overwritten
            GateSystem.RemoveChests(0, top - 1, w, Main.maxTilesY);

            // 1. Fill the band with ash, carve the open cavern, flood the low spots with lava
            for (int x = 0; x < w; x++)
            {
                for (int y = top; y < Main.maxTilesY; y++)
                {
                    Tile t = Main.tile[x, y];
                    bool open = y >= ceil[x] && y <= floor[x];
                    t.HasTile = !open;
                    t.Slope = SlopeType.Solid;
                    t.IsHalfBlock = false;
                    if (!open) t.TileType = TileID.Ash;
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                    if (open && y >= lavaY)
                    {
                        t.LiquidType = LiquidID.Lava;
                        t.LiquidAmount = 255;
                    }
                }
                if (x % 100 == 0) progress.Set(0.35f * x / w);
            }

            // 2. Stalactites from the ceiling
            for (int i = 0; i < (WorldLayout.IsTall ? 0 : w / 14); i++)
            {
                int x = rand.Next(20, w - 20);
                int len = (int)(rand.Next(8, 46) * reach);
                int baseW = rand.Next(2, 6);
                for (int k = 0; k < len; k++)
                {
                    int half = (int)(baseW * (1.0 - (double)k / len));
                    for (int dx = -half; dx <= half; dx++)
                        PutAsh(x + dx, ceil[x] + k);
                }
            }
            progress.Set(0.5f);

            // 3. Spires rising from the floor
            for (int i = 0; i < w / 20; i++)
            {
                int x = rand.Next(20, w - 20);
                int h = (int)(rand.Next(14, 62) * reach);
                int baseW = rand.Next(3, 8);
                for (int k = 0; k < h; k++)
                {
                    int half = (int)(baseW * (1.0 - (double)k / h));
                    for (int dx = -half; dx <= half; dx++)
                        PutAsh(x + dx, floor[x] - k);
                }
            }
            progress.Set(0.65f);

            // 4. Floating ash isles in the open middle of the cavern
            for (int i = 0; i < (WorldLayout.IsTall ? 0 : w / 60); i++)
            {
                int x = rand.Next(60, w - 60);
                int lo = ceil[x] + 60, hi = Math.Min(floor[x], lavaY) - 60;
                if (hi <= lo) continue;
                int y = rand.Next(lo, hi);
                int rx = rand.Next(10, 29), ry = rand.Next(4, 9);
                for (int dx = -rx; dx <= rx; dx++)
                    for (int dy = -ry; dy <= ry; dy++)
                    {
                        if ((double)(dx * dx) / (rx * rx) + (double)(dy * dy) / (ry * ry) > 1.0) continue;
                        PutAsh(x + dx, y + dy);
                        if (dy < -ry / 2 && rand.NextBool(4))
                            PutTile(x + dx, y + dy, TileID.Hellstone);
                    }
            }
            progress.Set(0.8f);

            // 5. Hellstone veins in the walls and floor
            for (int i = 0; i < (int)(w / 8 * tall); i++)
            {
                int x = rand.Next(20, w - 20);
                int y = rand.Next(top + 10, Main.maxTilesY - 10);
                if (!WorldGen.InWorld(x, y, 10) || !Main.tile[x, y].HasTile) continue;
                WorldGen.TileRunner(x, y, rand.Next(5, 10), rand.Next(4, 9), TileID.Hellstone);
            }

            // 6. Frame tiles
            for (int x = 1; x < w - 1; x++)
            {
                for (int y = top - 2; y < Main.maxTilesY - 1; y++)
                    WorldGen.SquareTileFrame(x, y, false);
                if (x % 100 == 0) progress.Set(0.8f + 0.2f * x / w);
            }
        }

        /// <summary>
        /// Replaces the vanilla "Hellforge" pass, which loops forever unless vanilla hell houses exist.
        /// Places hellforges on dry ash ground in the cavern, with a hard cap on attempts.
        /// </summary>
        public static void PlaceHellforges(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Placing hellforges";
            var rand = WorldGen.genRand;
            int top = ScriptureWorldSystem.UnderworldTop;
            int count = Math.Max(3, Main.maxTilesX / 200);

            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < 500; attempt++)
                {
                    int x = rand.Next(100, Main.maxTilesX - 100);
                    int y = FindGround(x, top + 30, Main.maxTilesY - 10);
                    if (y < 0) continue;

                    bool ok = true;
                    for (int dx = -1; dx <= 1 && ok; dx++)
                    {
                        Tile ground = Main.tile[x + dx, y];
                        if (!ground.HasTile || ground.TileType != TileID.Ash) { ok = false; break; }
                        for (int dy = 1; dy <= 2; dy++)
                        {
                            Tile air = Main.tile[x + dx, y - dy];
                            if (air.HasTile || air.LiquidAmount > 0) { ok = false; break; }
                        }
                    }
                    if (!ok) continue;

                    WorldGen.Place3x2(x, y - 1, TileID.Hellforge);
                    Tile placed = Main.tile[x, y - 1];
                    if (placed.HasTile && placed.TileType == TileID.Hellforge)
                        break;
                }
                progress.Set((float)(i + 1) / count);
            }
        }

        /// <summary>First solid tile (scanning downward) that has open air directly above it.</summary>
        private static int FindGround(int x, int startY, int endY)
        {
            for (int y = startY; y < endY; y++)
            {
                if (Main.tile[x, y].HasTile && !Main.tile[x, y - 1].HasTile)
                    return y;
            }
            return -1;
        }

        private static void PutAsh(int x, int y) => PutTile(x, y, TileID.Ash);

        private static void PutTile(int x, int y, ushort type)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = type;
            t.LiquidAmount = 0;
        }
    }
}
