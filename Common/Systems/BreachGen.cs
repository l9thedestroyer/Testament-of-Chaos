using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using ScriptureMod.Content.Items.Gear;
using ScriptureMod.Content.Tiles.Breach;
using ScriptureMod.Content.Tiles.Ores;
using ScriptureMod.Content.Walls;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Builds the Fallen City and the Hellbreach on the surface, one on each side of spawn.</summary>
    public static class BreachGen
    {
        private const int FallenHalf = 180; // half the width of the Fallen City, in tiles
        private const int HellHalf = 100;   // half the width of the Hellbreach
        private const int Thickness = 45;   // depth of its ground

        public static void Generate(GenerationProgress progress, GameConfiguration configuration)
        {
            progress.Message = "Heaven falls and Hell breaks loose";
            var rand = WorldGen.genRand;
            bool fallenLeft = rand.NextBool();

            int fallen = FindSite(fallenLeft ? 0.22 : 0.60, FallenHalf);
            int hell = FindSite(fallenLeft ? 0.60 : 0.22, HellHalf);

            int[] floor = Ground(fallen, FallenHalf, 16, (ushort)ModContent.TileType<FallenMarble>(), (ushort)ModContent.WallType<FallenWall>());
            Ruins(fallen, floor);
            int bottom = Math.Min(floor[FallenHalf] + 320, WorldLayout.HellTop - 40);
            Fill(fallen, floor, bottom);
            BuriedCities(fallen, floor[FallenHalf], bottom);
            ExtraVeins(ModContent.TileType<FallenMarble>(), floor[FallenHalf] + 40, bottom,
                y => fallen + ShaftCentre(y) + rand.Next(-ShaftHalf + 4, ShaftHalf - 4),
                ModContent.TileType<FulmeniteOreTile>(), ModContent.TileType<AquaviteOreTile>(),
                ModContent.TileType<AgapiteOreTile>(), ModContent.TileType<SophiteOreTile>(),
                ModContent.TileType<ElpiditeOreTile>());
            Veins(fallen, floor, ModContent.TileType<FallenMarble>(), ModContent.TileType<FulmeniteOreTile>(),
                ModContent.TileType<AquaviteOreTile>(), ModContent.TileType<AgapiteOreTile>(),
                ModContent.TileType<SophiteOreTile>(), ModContent.TileType<ElpiditeOreTile>());
            Frame(fallen, FallenHalf, 40, bottom + 20);

            floor = Ground(hell, HellHalf, 8, (ushort)ModContent.TileType<ScorchedRock>(), (ushort)ModContent.WallType<ScorchedWall>());
            Breach(hell, floor);
            var caves = Rift(hell, floor[HellHalf]);
            CaveVeins(caves, ModContent.TileType<ScorchedRock>(), ModContent.TileType<IriteOreTile>(),
                ModContent.TileType<CindriteOreTile>(), ModContent.TileType<MaliciteOreTile>(),
                ModContent.TileType<DeliriteOreTile>(), ModContent.TileType<GloomiteOreTile>());
            Veins(hell, floor, ModContent.TileType<ScorchedRock>(), ModContent.TileType<IriteOreTile>(),
                ModContent.TileType<CindriteOreTile>(), ModContent.TileType<MaliciteOreTile>(),
                ModContent.TileType<DeliriteOreTile>(), ModContent.TileType<GloomiteOreTile>());
            Frame(hell, 180, floor[HellHalf] - 120, Main.maxTilesY - 40);
        }

        /// <summary>The first natural ground below the sky, ignoring clouds and the mod's islands.</summary>
        private static int Surface(int x)
        {
            int y = WorldLayout.IsTall ? WorldLayout.HeavenBottom + 10 : (int)(Main.worldSurface * 0.35);
            for (; y < Main.maxTilesY - 250; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && t.TileType < TileID.Count && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType] &&
                    t.TileType != TileID.Cloud && t.TileType != TileID.RainCloud)
                    return y;
            }
            return (int)Main.worldSurface;
        }

        private static bool Precious(int type) =>
            type == TileID.BlueDungeonBrick || type == TileID.GreenDungeonBrick || type == TileID.PinkDungeonBrick ||
            type == TileID.LihzahrdBrick;

        /// <summary>Picks a spot in one third of the map that stays clear of the Dungeon and Temple.</summary>
        private static int FindSite(double from, int half)
        {
            int best = (int)(Main.maxTilesX * (from + 0.09)), fewest = int.MaxValue;
            for (int attempt = 0; attempt < 30 && fewest > 0; attempt++)
            {
                int x = (int)(Main.maxTilesX * (from + WorldGen.genRand.NextDouble() * 0.18));
                int surface = Surface(x), found = 0;
                for (int i = x - half; i <= x + half; i += 3)
                    for (int j = surface - 40; j <= surface + 60; j += 3)
                        if (WorldGen.InWorld(i, j, 20) && Main.tile[i, j].HasTile && Precious(Main.tile[i, j].TileType))
                            found++;
                foreach (var c in ScriptureWorldSystem.Cities)
                    if (Math.Abs(c.X - x) < c.HalfW + half / 2) found += 1;
                if (found < fewest) { best = x; fewest = found; }
            }
            return best;
        }

        private static bool Ours(ModTile tile) => tile is BreachBlock || tile is BreachOreTile;

        private static bool CanChange(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 20)) return false;
            // never cut into the sky cities, or into anything else the mod has built
            foreach (var c in ScriptureWorldSystem.Cities)
                if (x >= c.X - c.HalfW - 6 && x <= c.X + c.HalfW + 6 && y >= c.Y - 95 && y <= c.Y + c.Depth + 14)
                    return false;
            Tile here = Main.tile[x, y];
            if (here.HasTile && here.TileType >= TileID.Count && !Ours(TileLoader.GetTile(here.TileType))) return false;
            if (here.WallType >= WallID.Count && here.WallType != ModContent.WallType<FallenWall>() &&
                here.WallType != ModContent.WallType<ScorchedWall>()) return false;

            // leave chests (and what holds them up), dungeon and temple alone
            for (int up = 0; up <= 2; up++)
                if (Main.tile[x, y - up].HasTile && Main.tileContainer[Main.tile[x, y - up].TileType]) return false;
            return !(Main.tile[x, y].HasTile && Precious(Main.tile[x, y].TileType));
        }

        private static void Put(int x, int y, ushort type)
        {
            if (!CanChange(x, y)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = type;
            t.Slope = SlopeType.Solid;
            t.IsHalfBlock = false;
            t.LiquidAmount = 0;
        }

        private static void Empty(int x, int y)
        {
            if (!CanChange(x, y)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = false;
            t.LiquidAmount = 0;
        }

        private static void Wall(int x, int y, ushort type)
        {
            if (!CanChange(x, y)) return;
            Tile t = Main.tile[x, y];
            t.WallType = type;
        }

        /// <summary>Clears the land above and lays a bowl-shaped bed of new ground. Returns its top, per column.</summary>
        private static int[] Ground(int cx, int half, int bowl, ushort block, ushort wall)
        {
            int left = Surface(cx - half - 1), right = Surface(cx + half + 1);
            var floor = new int[half * 2 + 1];
            int rough = 0;

            for (int dx = -half; dx <= half; dx++)
            {
                int x = cx + dx;
                double across = (dx + half) / (double)(half * 2);
                double edge = dx / (double)half;
                if (WorldGen.genRand.NextBool(4)) rough = Math.Clamp(rough + WorldGen.genRand.Next(-1, 2), -2, 2);

                int y = (int)(left + (right - left) * across + bowl * (1 - edge * edge)) + (Math.Abs(dx) > half - 6 ? 0 : rough);
                floor[dx + half] = y;

                for (int j = Math.Min(y - 70, Surface(x) - 30); j < y; j++)
                {
                    Empty(x, j);
                    Wall(x, j, 0);
                }
                for (int j = y; j <= y + Thickness; j++)
                {
                    Put(x, j, block);
                    Wall(x, j, j > y + 1 ? wall : (ushort)0);
                }
            }
            return floor;
        }

        /// <summary>Leaning, broken towers, rubble and the cracked dome of a fallen cathedral.</summary>
        private static void Ruins(int cx, int[] floor)
        {
            var rand = WorldGen.genRand;
            int half = floor.Length / 2;
            ushort marble = (ushort)ModContent.TileType<FallenMarble>();
            ushort gold = (ushort)ModContent.TileType<FallenGold>();
            ushort wall = (ushort)ModContent.WallType<FallenWall>();

            for (int dx = -half + 14; dx < half - 20; dx += rand.Next(24, 34))
            {
                if (Math.Abs(dx + 6) < 30) continue;          // room for the dome
                int width = rand.Next(9, 15), height = rand.Next(12, 28);
                double lean = rand.Next(-30, 31) / 100.0;
                int ground = floor[dx + half] + 3;            // part buried

                for (int up = 0; up < height; up++)
                    for (int i = 0; i < width; i++)
                    {
                        int x = cx + dx + i + (int)(up * lean), y = ground - up;
                        if (up > height - 6 && rand.Next(6) < up - (height - 6)) continue;      // jagged top
                        bool side = i == 0 || i == width - 1;
                        if (!side || up <= 6) Wall(x, y, wall);
                        // side walls have a gap at the bottom, so you can walk through
                        if (side && (up < 3 || up > 7) && !rand.NextBool(12)) Put(x, y, up % 9 == 8 ? gold : marble);
                        else if (up > 7 && up % 9 == 0 && i > 1 && i < width / 2 + 2) Put(x, y, marble);
                    }
            }

            // the great dome, lying on its side
            int centre = floor[half] + 6;
            const int R = 24;
            for (int dx = -R; dx <= R; dx++)
                for (int dy = -R; dy <= 0; dy++)
                {
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    int x = cx + dx, y = centre + dy + dx / 4;
                    if (d > R || (dx > 6 && dx < 13 && dy < -8)) continue;      // a great crack
                    if (d > R - 3) Put(x, y, gold);
                    else Wall(x, y, wall);
                }

            for (int n = 0; n < 80; n++)                       // rubble
            {
                int dx = rand.Next(-half + 4, half - 4), size = rand.Next(1, 4);
                for (int i = 0; i < size; i++)
                    Put(cx + dx + i, floor[dx + i + half] - 1, rand.NextBool(4) ? gold : marble);
            }
        }

        /// <summary>A torn-open fissure, pools of lava and jagged spines of rock.</summary>
        private static void Breach(int cx, int[] floor)
        {
            var rand = WorldGen.genRand;
            ushort rock = (ushort)ModContent.TileType<ScorchedRock>();
            ushort ember = (ushort)ModContent.TileType<BreachEmber>();

            foreach (int at in new[] { -82, -56, 54, 80 })      // shallow pools
                for (int dx = -7; dx <= 7; dx++)
                {
                    int x = cx + at + dx, top = floor[at + HellHalf];
                    int deep = 4 - Math.Abs(dx) / 2;
                    for (int y = floor[at + dx + HellHalf]; y < top; y++) Empty(x, y);
                    for (int y = top; y < top + deep; y++) { Empty(x, y); Lava(x, y); }
                }

            for (int dx = -HellHalf + 10; dx < HellHalf - 10; dx += rand.Next(9, 18))
            {
                if (Math.Abs(dx) < 44 || Math.Abs(Math.Abs(dx) - 55) < 10 || Math.Abs(Math.Abs(dx) - 81) < 10) continue;
                int height = rand.Next(6, 20), lean = dx < 0 ? 1 : -1;       // they curl toward the breach
                for (int up = 0; up < height; up++)
                {
                    int width = 1 + (height - up) / 6;
                    for (int i = 0; i < width; i++)
                        Put(cx + dx + i + lean * (up * up / 40), floor[dx + HellHalf] - up, up == height - 1 ? ember : rock);
                }
            }
        }

        private static void Lava(int x, int y)
        {
            if (!CanChange(x, y)) return;
            Tile t = Main.tile[x, y];
            t.LiquidType = LiquidID.Lava;
            t.LiquidAmount = 255;
        }

        // ------------------------------------------------------------ the Fallen City: from the sky to the deep

        private static int ShaftCentre(int y) => (int)(Math.Sin(y / 55.0) * 40);

        private const int ShaftHalf = 92;   // half the width of the buried column

        /// <summary>Packs the ground solid all the way down where the cities ploughed in.</summary>
        private static void Fill(int cx, int[] floor, int bottom)
        {
            ushort marble = (ushort)ModContent.TileType<FallenMarble>();
            ushort wall = (ushort)ModContent.WallType<FallenWall>();
            int half = floor.Length / 2, surface = floor[half];

            for (int y = surface - 4; y <= bottom + 12; y++)
            {
                int centre = cx + ShaftCentre(y);
                int radius = ShaftHalf + (int)(Math.Sin(y / 13.0) * 4);
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int column = Math.Clamp(centre + dx - cx + half, 0, floor.Length - 1);
                    if (y < floor[column] + 10) continue;     // leave the surface ruins as they are
                    Put(centre + dx, y, marble);
                    Wall(centre + dx, y, wall);
                }
            }
        }

        /// <summary>The fallen cities, tipped over and swallowed by the ground.</summary>
        private static void BuriedCities(int cx, int surface, int bottom)
        {
            var rand = WorldGen.genRand;
            int number = 0;
            for (int y = surface + 90; y <= bottom - 20; y += rand.Next(72, 82), number++)
            {
                int side = number % 2 == 0 ? 1 : -1;
                int x = cx + ShaftCentre(y) + side * rand.Next(8, 36);
                Chunk(x, y, side * rand.Next(15, 36) * Math.PI / 180.0);
            }
        }

        /// <summary>One tipped-over piece of city: every tile is found by rotating it back upright.</summary>
        private static void Chunk(int cx, int cy, double angle)
        {
            ushort marble = (ushort)ModContent.TileType<FallenMarble>();
            ushort gold = (ushort)ModContent.TileType<FallenGold>();
            ushort wall = (ushort)ModContent.WallType<FallenWall>();
            (int left, int right, int height)[] buildings = { (-28, -17, 18), (-11, 9, 13), (14, 27, 23) };
            double cos = Math.Cos(angle), sin = Math.Sin(angle);

            for (int dx = -48; dx <= 48; dx++)
                for (int dy = -48; dy <= 40; dy++)
                {
                    double u = dx * cos + dy * sin;          // along the street
                    double v = -dx * sin + dy * cos;         // below the street
                    int x = cx + dx, y = cy + dy;

                    if (v >= 0)
                    {
                        if (Math.Abs(u) <= 31 && v <= 14 * (1 - u * u / 961) + 2)
                            Put(x, y, v < 1.5 ? gold : marble);
                        continue;
                    }

                    foreach (var b in buildings)
                    {
                        if (u < b.left || u > b.right) continue;
                        double middle = (b.left + b.right) / 2.0;
                        double peak = ((b.right - b.left) / 2.0 - Math.Abs(u - middle)) * 0.9;
                        if (v < -b.height)
                        {
                            if (v >= -b.height - peak) Put(x, y, gold);
                        }
                        else
                        {
                            bool side = u - b.left < 1.6 || b.right - u < 1.6;
                            bool storey = -v % 9 >= 7.6 && u < middle;
                            Wall(x, y, wall);
                            if (v < -b.height + 2) Put(x, y, gold);
                            else if ((side && v < -5) || storey) Put(x, y, marble);
                            else Empty(x, y);
                        }
                    }
                }
        }

        // ------------------------------------------------------------ the Hellbreach: bottom of the world to the top

        private static int riftTop;         // the ground, where the breach bursts out

        /// <summary>Winds wider and wider below the ground; the mouth sits in the middle of the biome.</summary>
        private static int RiftCentre(int y)
        {
            double depth = Math.Max(0, y - riftTop);
            return (int)(Math.Sin(depth / 100.0) * 55 + Math.Sin(depth / 37.0) * 12);
        }

        /// <summary>
        /// A wide, solid vein of Hell's rock from the Pit to the ground, with one main cave running
        /// down it and smaller caves branching off. Returns points inside the caves.
        /// </summary>
        private static List<Point> Rift(int cx, int surface)
        {
            var rand = WorldGen.genRand;
            ushort rock = (ushort)ModContent.TileType<ScorchedRock>();
            ushort ember = (ushort)ModContent.TileType<BreachEmber>();
            ushort wall = (ushort)ModContent.WallType<ScorchedWall>();
            int bottom = Main.maxTilesY - 45, outer = 75;
            riftTop = surface;

            for (int y = surface; y < bottom; y++)
            {
                int centre = cx + RiftCentre(y);
                if (y % 3 == 0) outer = Math.Clamp(outer + rand.Next(-1, 2), 68, 82);
                for (int dx = -outer; dx <= outer; dx++)
                {
                    Put(centre + dx, y, rock);
                    Wall(centre + dx, y, wall);
                }
            }

            // the main cave: wanders from side to side, swelling and narrowing
            var caves = new List<Point>();
            double radius = 7, drift = 0;
            int nextBranch = surface + 30;
            for (int y = surface - 3; y < bottom; y += 2)
            {
                int depth = Math.Max(0, y - surface);
                drift = Math.Clamp(drift + rand.NextDouble() * 4 - 2, -20, 20);
                radius = Math.Clamp(radius + rand.NextDouble() * 2 - 1, 5, 10);
                double wander = Math.Min(1.0, depth / 60.0) * (Math.Sin(depth / 28.0) * 22 + drift);
                int x = cx + RiftCentre(y) + (int)wander;
                Dig(x, y, (int)radius + Math.Max(0, 20 - depth) / 4);      // wider at the entrance
                caves.Add(new Point(x, y));

                if (y >= nextBranch)
                {
                    Branch(cx, x, y, rand.NextBool() ? 1 : -1, caves);
                    nextBranch = y + rand.Next(30, 55);
                }
            }

            // glowing embers in the cave walls, to see by
            for (int n = caves.Count / 4; n > 0; n--)
                if (CaveEdge(caves, out int x, out int y))
                    for (int i = 0; i < 2; i++)
                        if (Main.tile[x + i, y].HasTile && Main.tile[x + i, y].TileType == rock)
                            Put(x + i, y, ember);

            // the ground torn upward and outward around the entrance
            for (int way = -1; way <= 1; way += 2)
                for (int n = 0; n < 3; n++)
                {
                    int start = 18 + n * 7, length = rand.Next(30, 44) - n * 9;
                    for (int i = 0; i < length; i++)
                        for (int t = 0; t <= (length - i) / 6; t++)
                            Put(cx + way * (start + i / 2 + t), surface - i, i >= length - 2 ? ember : rock);
                }

            return caves;
        }

        /// <summary>A side tunnel that stays inside the breach and ends in a small chamber.</summary>
        private static void Branch(int cx, int startX, int startY, int way, List<Point> caves)
        {
            var rand = WorldGen.genRand;
            double x = startX, y = startY, slope = rand.NextDouble() - 0.4;
            for (int n = rand.Next(15, 36); n > 0; n--)
            {
                slope = Math.Clamp(slope + rand.NextDouble() * 0.6 - 0.3, -0.8, 0.9);
                double nx = x + way * 2, ny = y + slope * 2;
                if (ny >= Main.maxTilesY - 55 || ny <= riftTop + 12 ||
                    Math.Abs(nx - cx - RiftCentre((int)ny)) > 58) break;
                x = nx;
                y = ny;
                Dig((int)x, (int)y, rand.Next(3, 5));
                caves.Add(new Point((int)x, (int)y));
            }
            Dig((int)x, (int)y, rand.Next(7, 11));
        }

        /// <summary>A rough-edged round hole.</summary>
        private static void Dig(int cx, int cy, int r)
        {
            for (int dx = -r - 1; dx <= r + 1; dx++)
                for (int dy = -r - 1; dy <= r + 1; dy++)
                    if (dx * dx + dy * dy <= r * r + WorldGen.genRand.Next(-r, r + 1))
                        Empty(cx + dx, cy + dy);
        }

        /// <summary>Picks a block on the wall of a cave.</summary>
        private static bool CaveEdge(List<Point> caves, out int x, out int y)
        {
            var rand = WorldGen.genRand;
            Point from = caves[rand.Next(caves.Count)];
            double angle = rand.NextDouble() * Math.PI * 2;
            for (int step = 0; step < 30; step++)
            {
                x = from.X + (int)(Math.Cos(angle) * step);
                y = from.Y + (int)(Math.Sin(angle) * step);
                if (!WorldGen.InWorld(x, y, 25)) break;
                if (Main.tile[x, y].HasTile) return true;
            }
            x = y = 0;
            return false;
        }

        // ------------------------------------------------------------ ores

        /// <summary>Scatters veins of each ore through the new ground.</summary>
        private static void Veins(int cx, int[] floor, int ground, params int[] ores)
        {
            var rand = WorldGen.genRand;
            int half = floor.Length / 2;
            for (int k = 0; k < ores.Length; k++)
            {
                int ore = ores[k];
                for (int vein = 0; vein < (int)(22 * half / 100 * OreData.VeinWeight[k]); vein++)
                {
                    int dx = rand.Next(-half + 3, half - 3);
                    int x = cx + dx, y = floor[dx + half] + rand.Next(1, Thickness - 3);
                    Vein(x, y, ground, ore);
                }
            }
        }

        private static void Vein(int x, int y, int ground, int ore)
        {
            var rand = WorldGen.genRand;
            for (int n = rand.Next(6, 12); n > 0; n--)
            {
                for (int i = 0; i <= 1; i++)
                    for (int j = 0; j <= 1; j++)
                        if (WorldGen.InWorld(x + i, y + j, 20) && Main.tile[x + i, y + j].HasTile &&
                            Main.tile[x + i, y + j].TileType == ground)
                        {
                            Tile t = Main.tile[x + i, y + j];
                            t.TileType = (ushort)ore;
                        }
                x += rand.Next(-1, 2);
                y += rand.Next(-1, 2);
            }
        }

        /// <summary>Lines the cave walls with veins of each ore.</summary>
        private static void CaveVeins(List<Point> caves, int ground, params int[] ores)
        {
            for (int k = 0; k < ores.Length; k++)
                for (int vein = 0; vein < (int)(caves.Count / 9 * OreData.VeinWeight[k]); vein++)
                    if (CaveEdge(caves, out int x, out int y))
                        Vein(x, y, ground, ores[k]);
        }

        /// <summary>More veins down the buried column.</summary>
        private static void ExtraVeins(int ground, int top, int bottom, Func<int, int> column, params int[] ores)
        {
            if (bottom <= top) return;
            for (int k = 0; k < ores.Length; k++)
                for (int vein = 0; vein < (int)(45 * OreData.VeinWeight[k]); vein++)
                {
                    int y = WorldGen.genRand.Next(top, bottom);
                    Vein(column(y), y, ground, ores[k]);
                }
        }

        private static void Frame(int cx, int half, int top, int bottom)
        {
            for (int x = cx - half - 5; x <= cx + half + 5; x++)
                for (int y = top; y <= bottom; y++)
                {
                    if (!WorldGen.InWorld(x, y, 20)) continue;
                    WorldGen.SquareTileFrame(x, y, true);
                    WorldGen.SquareWallFrame(x, y, true);
                }
        }
    }
}
