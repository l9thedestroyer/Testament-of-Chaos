using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using ScriptureMod.Content.Tiles;
using ScriptureMod.Content.Walls;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Builds the sky cities as the very last worldgen pass: the huge capital Zion (its own palette
    /// and biome) plus widely spread towns of random small / medium / large size that share a second
    /// palette and biome. The area is wiped first, so nothing else can be inside a city.
    /// </summary>
    public static class SkyCities
    {
        private const int Small = 0, Medium = 1, Large = 2, Capital = 3;

        /// <summary>The waystone's plaza reaches this many tiles either side of the shrine's centre column.</summary>
        public const int PlazaHalf = 9;

        /// <summary>
        /// Centre column of a city's waystone shrine. Towns: the middle of the island. Zion's middle is the cathedral,
        /// so its shrine stands in the open street just west of the west bell tower.
        /// </summary>
        public static int ShrineCenter(int cx, int halfW, bool capital)
        {
            if (!capital) return cx;
            int cathHalf = Math.Clamp((int)(halfW * 0.28), 24, 80);
            return cx - cathHalf - 29;
        }

        private sealed class Style
        {
            public ushort Cloud, Stone, Mist, Block, Roof, Wall;
        }

        private static Style zion, town, cur;

        private static void InitStyles()
        {
            ushort mist = (ushort)ModContent.TileType<MistCloud>();
            zion = new Style
            {
                Cloud = (ushort)ModContent.TileType<ZionCloud>(),
                Stone = (ushort)ModContent.TileType<ZionStone>(),
                Block = (ushort)ModContent.TileType<ZionMarble>(),
                Roof = (ushort)ModContent.TileType<ZionGold>(),
                Wall = (ushort)ModContent.WallType<ZionWall>(),
                Mist = mist
            };
            town = new Style
            {
                Cloud = (ushort)ModContent.TileType<CityCloud>(),
                Stone = (ushort)ModContent.TileType<CityStone>(),
                Block = (ushort)ModContent.TileType<CityBrick>(),
                Roof = (ushort)ModContent.TileType<CityRoof>(),
                Wall = (ushort)ModContent.WallType<CityWall>(),
                Mist = mist
            };
        }

        // ================================================================== generation

        public static void Generate(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Raising the Sky Cities";
            InitStyles();
            var rand = WorldGen.genRand;
            ScriptureWorldSystem.Cities.Clear();

            int W = Main.maxTilesX;
            int left = 260, right = W - 260;

            // Lowest y an island may reach: clear of the highest mountain peaks. Cities sit as low as that
            // allows, which leaves the whole sky above them free for the Heaven / boss zone.
            int skyFloor = (int)(GenVars.worldSurfaceLow - 25);
            skyFloor = Math.Clamp(skyFloor, 150, (int)(Main.worldSurface * 0.8));
            if (WorldLayout.IsTall)
                skyFloor = WorldLayout.HeavenBottom - 30;   // cities stay inside the Heaven band

            // ---------------- Zion: 2x - 4x the size of the old citadel (which had a half-width of 85)
            double k = 2.0 + rand.NextDouble() * 2.0;
            int zHalf = (int)Math.Min(85 * k, W * 0.075);
            int zDepth = (int)(34 + 7 * k);                       // 48 - 62
            int zx = W / 2;
            int townBase = Math.Max(100, skyFloor - zDepth - 14);    // height of the lowest towns
            int zy = WorldLayout.IsTall ? WorldLayout.HeavenBottom / 2 : townBase;

            cur = zion;
            Wipe(zx - zHalf - 8, zy - 100, zx + zHalf + 8, zy + zDepth + 16);
            BuildIsland(zx, zy, zHalf, zDepth);
            BuildCapital(zx, zy, zHalf, k);
            ScriptureWorldSystem.Cities.Add(new SkyCityInfo { X = zx, Y = zy, HalfW = zHalf, Depth = zDepth, Capital = true });

            // Everything above this line is left empty for the Heaven biome and the final boss zone.
            ScriptureWorldSystem.HeavenZoneBottomY = Math.Max(20, zy - 90);
            progress.Set(0.35f);

            // ---------------- Towns: spread over the free stretches on either side of Zion
            int townCount = Math.Max(3, W / 900);
            int leftStart = left, leftEnd = zx - zHalf - 70;
            int rightStart = zx + zHalf + 70, rightEnd = right;
            int lenL = Math.Max(0, leftEnd - leftStart);
            int lenR = Math.Max(0, rightEnd - rightStart);

            int nL = lenL + lenR == 0 ? 0 : (int)Math.Round(townCount * (double)lenL / (lenL + lenR));
            if (lenL < 160) nL = 0;
            int nR = townCount - nL;
            if (lenR < 160) { nL = townCount; nR = 0; }

            int built = 0;
            built += BuildTowns(leftStart, lenL, nL, skyFloor, townBase, progress, built, townCount);
            built += BuildTowns(rightStart, lenR, nR, skyFloor, townBase, progress, built, townCount);

            // Tall worlds have plenty of Heaven, so stack more rows of towns above the first one.
            if (WorldLayout.IsTall)
            {
                int perRow = W / 800;
                for (int row = 1; row <= 4; row++)
                {
                    int rowY = townBase - row * 210;
                    if (rowY < 450) break;
                    int shift = row % 2 == 0 ? 0 : (right - left) / perRow / 2;   // stagger the rows
                    // rows level with Zion are split in two, so no town is ever built over it
                    if (rowY > zy - 185 && rowY < zy + 215)
                    {
                        BuildTowns(leftStart + shift, lenL - shift, perRow / 2, skyFloor, townBase, progress, 0, perRow, rowY);
                        BuildTowns(rightStart + shift, lenR - shift, perRow / 2, skyFloor, townBase, progress, 0, perRow, rowY);
                    }
                    else
                        BuildTowns(left + shift, right - left - shift, perRow, skyFloor, townBase, progress, 0, perRow, rowY);
                    ScriptureWorldSystem.HeavenZoneBottomY = Math.Min(ScriptureWorldSystem.HeavenZoneBottomY, Math.Max(20, rowY - 130));
                }
            }

            // keep the capital first in the list
            ScriptureWorldSystem.Cities.Sort((a, b) => b.Capital.CompareTo(a.Capital));

            // the Fountain of Ambrosia in Zion, and a waystone at each gate of every city
            CityFeatures.PlaceAll(true);
            WaystoneSystem.FeaturesPlaced = true;
            WaystoneSystem.ShrinesPlaced = true;
        }

        private static int BuildTowns(int start, int length, int count, int skyFloor, int townBase,
            GenerationProgress progress, int doneSoFar, int total, int rowY = 0)
        {
            if (count <= 0 || length <= 0) return 0;
            var rand = WorldGen.genRand;
            double slot = length / (double)count;
            int made = 0;

            for (int i = 0; i < count; i++)
            {
                // random size class
                int roll = rand.Next(100);
                int sc = roll < 35 ? Small : roll < 75 ? Medium : Large;
                int halfW, depth;
                switch (sc)
                {
                    case Small:  halfW = rand.Next(30, 43); depth = rand.Next(12, 17); break;
                    case Medium: halfW = rand.Next(50, 65); depth = rand.Next(16, 23); break;
                    default:     halfW = rand.Next(72, 91); depth = rand.Next(22, 31); break;
                }
                // never wider than the slot it lives in
                halfW = Math.Min(halfW, (int)(slot / 2) - 16);
                if (halfW < 26) halfW = 26;

                int cx = (int)(start + (i + 0.5) * slot + (rand.NextDouble() - 0.5) * slot * 0.3);

                int lo = Math.Max(80, townBase - 50);
                int hi = skyFloor - depth - 14;
                if (hi <= lo) hi = lo + 1;
                int cy = rowY > 0 ? rowY + rand.Next(-30, 31) : rand.Next(lo, hi);

                cur = town;
                Wipe(cx - halfW - 8, cy - 100, cx + halfW + 8, cy + depth + 16);
                BuildIsland(cx, cy, halfW, depth);
                BuildCity(cx, cy, halfW, sc);
                ScriptureWorldSystem.Cities.Add(new SkyCityInfo { X = cx, Y = cy, HalfW = halfW, Depth = depth, Capital = false });
                made++;
                progress.Set(0.35f + 0.65f * (doneSoFar + made) / total);
            }
            return made;
        }

        /// <summary>Clears everything in the rectangle so nothing foreign can end up inside a city.</summary>
        private static void Wipe(int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                }
        }

        // ================================================================== islands

        /// <summary>Flat-topped cloud island: cloud surface, stone body, mist underside.</summary>
        private static void BuildIsland(int cx, int topY, int halfW, int depth)
        {
            var rand = WorldGen.genRand;
            for (int dx = -halfW; dx <= halfW; dx++)
            {
                double t = 1.0 - (double)(dx * dx) / (halfW * halfW);
                int d = (int)(depth * Math.Pow(t, 0.7)) + (t > 0.05 ? rand.Next(0, 2) : 0);

                for (int dy = 0; dy <= d; dy++)
                {
                    ushort type = dy <= 1 ? cur.Cloud
                                : dy < d * 0.65 ? cur.Stone
                                : cur.Mist;
                    SetTile(cx + dx, topY + dy, type);
                }

                // hanging wisps of mist under the island
                if (d > 2 && rand.NextBool(6))
                {
                    int len = rand.Next(2, 10);
                    for (int i = 1; i <= len; i++)
                        SetTile(cx + dx, topY + d + i, cur.Mist);
                }
            }
        }

        // ================================================================== city layout

        private static void BuildCity(int cx, int G, int halfW, int sc)
        {
            // two streets growing outward from the middle, which is left open for the waystone's shrine
            Street(cx - PlazaHalf - 2, G, cx - halfW + 5, -1, sc);
            Street(cx + PlazaHalf + 2, G, cx + halfW - 5, +1, sc);
            FinishCity(cx, G, halfW);
        }

        /// <summary>The capital: a vast cathedral, great bell towers, then halls, towers and houses outward.</summary>
        private static void BuildCapital(int cx, int G, int halfW, double k)
        {
            int headroom = G - 18;                               // tiles available above street level
            double kv = Math.Min(k, 2.4);                        // heights grow slower than widths

            int cathHalf = Math.Clamp((int)(halfW * 0.28), 24, 80);
            int x0 = cx - cathHalf, x1 = cx + cathHalf;
            int cathW = x1 - x0 + 1;
            int shrink = Math.Max(2, (int)Math.Ceiling((cathW + 2) / 44.0));
            int roofRows = (cathW + 2) / (2 * shrink) + 1;
            int crossH = 12;

            int cathH = (int)(14 * kv);
            cathH = Math.Max(10, Math.Min(cathH, headroom - roofRows - crossH - 4));
            int towerH = Math.Max(16, Math.Min((int)(22 * kv), headroom - 14));

            BuildChapel(x0, x1, G, cathH, shrink, crossH);

            // two great bell towers flanking the cathedral
            BuildTower(x0 - 17, x0 - 5, G, towerH);
            BuildTower(x1 + 5, x1 + 17, G, towerH);

            // the west street starts beyond the open plaza that the waystone's shrine will stand in
            Street(ShrineCenter(cx, halfW, true) - PlazaHalf - 2, G, cx - halfW + 3, -1, Capital);
            Street(x1 + 22, G, cx + halfW - 3, +1, Capital);

            FinishCity(cx, G, halfW);
        }

        /// <summary>Gate posts at both ends, then tile framing for everything we touched.</summary>
        private static void FinishCity(int cx, int G, int halfW)
        {
            Post(cx - halfW + 2, G);
            Post(cx + halfW - 2, G);

            for (int x = cx - halfW - 3; x <= cx + halfW + 3; x++)
                for (int y = G - 95; y <= G + 80; y++)
                    if (WorldGen.InWorld(x, y, 10))
                    {
                        WorldGen.SquareTileFrame(x, y, true);
                        WorldGen.SquareWallFrame(x, y, true);
                    }
        }

        /// <summary>Lays buildings and lamp posts along the island surface in one direction.</summary>
        private static void Street(int start, int G, int end, int dir, int sc)
        {
            var rand = WorldGen.genRand;
            int headroom = G - 18;
            int cursor = start;

            // chances out of 12
            int towerChance = sc == Small ? 2 : sc == Medium ? 3 : sc == Large ? 4 : 4;
            int hallChance  = sc == Small ? 0 : sc == Medium ? 2 : sc == Large ? 3 : 4;

            while (true)
            {
                int roll = rand.Next(12);
                int kind = roll < towerChance ? 1 : roll < towerChance + hallChance ? 2 : 0;
                int w, h;
                switch (kind)
                {
                    case 1: // tower
                        w = sc == Capital ? 11 : 9;
                        h = sc == Small ? rand.Next(13, 18)
                          : sc == Medium ? rand.Next(15, 21)
                          : sc == Large ? rand.Next(17, 25)
                          : rand.Next(24, 36);
                        h = Math.Min(h, headroom - 14);
                        break;
                    case 2: // hall
                        w = rand.Next(17, 26);
                        h = sc == Capital ? rand.Next(11, 16) : rand.Next(9, 13);
                        break;
                    default: // house
                        w = rand.Next(9, 14);
                        h = rand.Next(6, 9);
                        break;
                }

                int x0 = dir > 0 ? cursor : cursor - w + 1;
                int x1 = dir > 0 ? cursor + w - 1 : cursor;
                if (dir > 0 ? x1 > end : x0 < end) break;

                if (kind == 1) BuildTower(x0, x1, G, h);
                else BuildHouse(x0, x1, G, h, kind == 2 ? 2 : 1);

                int gap = sc == Capital ? rand.Next(4, 10) : rand.Next(4, 8);
                int lampX = dir > 0 ? x1 + 1 + gap / 2 : x0 - 1 - gap / 2;
                Post(lampX, G);
                cursor = dir > 0 ? x1 + 1 + gap : x0 - 1 - gap;
            }
        }

        // ================================================================== buildings

        /// <summary>Houses and halls. Wider buildings get more furniture and a flatter roof.</summary>
        private static void BuildHouse(int x0, int x1, int G, int h, int roofShrink)
        {
            var rand = WorldGen.genRand;
            BuildBox(x0, x1, G, h);

            int mid = (x0 + x1) / 2;
            for (int m = mid - 8; m <= mid + 8; m += 8)
            {
                if (m < x0 + 4 || m > x1 - 4) continue;
                WorldGen.PlaceTile(m, G - 1, TileID.Tables, true, false, -1, 0);
                WorldGen.PlaceTile(m - 3, G - 1, TileID.Chairs, true, false, -1, 0);
                PlaceTorch(m, G - h);
            }
            if (x1 - x0 + 1 >= 11 && rand.NextBool(3))
                PlaceLootChest(x1 - 3, G);

            CarveDoor(x0, G);
            CarveDoor(x1, G);
            Finial(mid, Gable(x0, x1, G - h - 2, roofShrink), roofShrink == 2 ? 3 : 2);
        }

        private static void BuildTower(int x0, int x1, int G, int h)
        {
            BuildBox(x0, x1, G, h);
            int mid = (x0 + x1) / 2;

            // solid floors every 5 tiles with a 3-wide gap, alternating sides, so you can jump up
            int n = 1;
            for (int r = 5; r < h - 1; r += 5, n++)
            {
                for (int x = x0 + 1; x <= x1 - 1; x++)
                {
                    bool gap = n % 2 == 1 ? x <= x0 + 3 : x >= x1 - 3;
                    if (!gap) SetTile(x, G - r, cur.Block);
                }
                if (r + 3 <= h) PlaceTorch(mid, G - r - 3);
            }
            PlaceTorch(mid, G - 3);

            CarveDoor(x0, G);
            CarveDoor(x1, G);
            Finial(mid, Gable(x0, x1, G - h - 2, 1), 4);
        }

        /// <summary>The cathedral of Zion: wide hall, gold aisle, altar, loot, and a cross on the roof.</summary>
        private static void BuildChapel(int x0, int x1, int G, int h, int shrink, int crossH)
        {
            BuildBox(x0, x1, G, h);
            int cx = (x0 + x1) / 2;
            int half = (x1 - x0) / 2;

            // gold aisle down the middle
            for (int dx = -2; dx <= 2; dx++) SetTile(cx + dx, G, cur.Roof);

            // altar steps
            for (int dx = -5; dx <= 5; dx++) SetTile(cx + dx, G - 1, cur.Block);
            for (int dx = -3; dx <= 3; dx++) SetTile(cx + dx, G - 2, cur.Block);
            for (int dx = -2; dx <= 2; dx++) SetTile(cx + dx, G - 3, cur.Roof);

            // Heaven's altar, with a golden arch and two lights behind it
            ushort frame = (ushort)ModContent.WallType<AltarFrameWall>();
            ushort light = (ushort)ModContent.WallType<AltarLightWall>();
            for (int y = G - 18; y <= G - 4; y++)
            {
                SetWall(cx - 4, y, frame);
                SetWall(cx + 4, y, frame);
            }
            for (int dx = -4; dx <= 4; dx++) SetWall(cx + dx, G - 18, frame);
            SetWall(cx - 4, G - 19, light);
            SetWall(cx + 4, G - 19, light);
            SacredFurniture.Stamp<HeavenAltar>(cx - 2, G - 6);

            for (int dx = -(half - 6); dx <= half - 6; dx += 6)
                PlaceTorch(cx + dx, G - h);

            PlaceLootChest(x0 + 3, G);
            PlaceLootChest(x1 - 4, G);
            PlaceLootChest(cx - half / 2, G);
            PlaceLootChest(cx + half / 2, G);

            CarveDoor(x0, G);
            CarveDoor(x1, G);

            int apex = Gable(x0, x1, G - h - 2, shrink);
            for (int i = 1; i <= crossH; i++) SetTile(cx, apex - i, cur.Roof);
            for (int dx = -3; dx <= 3; dx++) SetTile(cx + dx, apex - crossH + 5, cur.Roof);
        }

        // ================================================================== the waystone shrine

        /// <summary>
        /// A small open shrine for the city's waystone: a marble floor with a gold runner, two lit pillars (background,
        /// so the street stays walkable), a back wall, a roof with a spire, and the waystone in the middle.
        /// The caller must have cleared the plaza first.
        /// </summary>
        internal static void BuildShrine(int sx, int G, bool capital)
        {
            InitStyles();
            cur = capital ? zion : town;

            // floor
            for (int dx = -8; dx <= 8; dx++)
                SetTile(sx + dx, G, Math.Abs(dx) <= 2 ? cur.Roof : cur.Block);

            // back wall of the alcove (open air, so only walls)
            for (int dx = -5; dx <= 5; dx++)
                for (int y = G - 7; y <= G - 1; y++)
                {
                    ClearTile(sx + dx, y);
                    SetWall(sx + dx, y);
                }

            // two pillars with a light each (walls, like the lamp posts: you can walk straight through)
            ushort shaft = capital ? (ushort)ModContent.WallType<ZionLampWall>()
                                   : (ushort)ModContent.WallType<CityLampWall>();
            for (int side = -1; side <= 1; side += 2)
            {
                int px = sx + side * 6;
                for (int k = 1; k <= 7; k++)
                {
                    ClearTile(px, G - k);
                    SetWall(px, G - k, shaft);
                }
                PlaceTorch(px, G - 7);
            }

            // roof slab, gable and a spire
            for (int dx = -8; dx <= 8; dx++)
                SetTile(sx + dx, G - 8, cur.Roof);
            int apex = Gable(sx - 7, sx + 7, G - 9, 2);
            Finial(sx, apex, 2);

            // the waystone itself, in the middle
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = 1; dy <= 4; dy++)
                    ClearTile(sx + dx, G - dy);
            SacredFurniture.Stamp<CelestialWaystone>(sx - 1, G - 4);

            for (int x = sx - 10; x <= sx + 10; x++)
                for (int y = G - 16; y <= G + 2; y++)
                    if (WorldGen.InWorld(x, y, 10))
                    {
                        WorldGen.SquareTileFrame(x, y, true);
                        WorldGen.SquareWallFrame(x, y, true);
                    }
        }

        // ================================================================== building pieces

        /// <summary>Solid shell with a cleared, walled interior and a block floor.</summary>
        private static void BuildBox(int x0, int x1, int G, int h)
        {
            for (int x = x0; x <= x1; x++)
            {
                SetTile(x, G, cur.Block);
                for (int y = G - h - 1; y <= G - 1; y++)
                {
                    bool edge = x == x0 || x == x1;
                    bool roof = y == G - h - 1;
                    if (edge || roof)
                    {
                        SetTile(x, y, roof ? cur.Roof : cur.Block);
                    }
                    else
                    {
                        // Background walls are drawn 8px larger than their tile on every side. Only
                        // interior tiles get one, so the solid 1-tile shell always covers the overhang.
                        ClearTile(x, y);
                        SetWall(x, y);
                    }
                }
            }
        }

        /// <summary>Triangular roof. Returns the y of the topmost row.</summary>
        private static int Gable(int x0, int x1, int baseY, int shrink)
        {
            int y = baseY;
            for (int k = 0; ; k++)
            {
                int l = x0 - 1 + k * shrink, r = x1 + 1 - k * shrink;
                if (l > r) break;
                for (int x = l; x <= r; x++) SetTile(x, y, cur.Roof);
                y--;
            }
            return y + 1;
        }

        /// <summary>A small spire on top of a roof.</summary>
        private static void Finial(int x, int apexY, int height)
        {
            for (int i = 1; i <= height; i++) SetTile(x, apexY - i, cur.Roof);
        }

        private static void CarveDoor(int x, int G)
        {
            for (int dy = 1; dy <= 3; dy++) ClearTile(x, G - dy);
            WorldGen.PlaceDoor(x, G - 2, TileID.ClosedDoor, 0);
        }

        /// <summary>A lamp post. The shaft is background wall, so it never blocks the street.</summary>
        private static void Post(int x, int G)
        {
            ushort shaft = cur == zion ? (ushort)ModContent.WallType<ZionLampWall>()
                                       : (ushort)ModContent.WallType<CityLampWall>();
            for (int k = 1; k <= 5; k++) SetWall(x, G - k, shaft);
            PlaceTorch(x, G - 5);
        }

        private static void PlaceTorch(int x, int y) =>
            WorldGen.PlaceTile(x, y, TileID.Torches, true, true, -1, TorchID.White);

        /// <summary>Skyware chest with a rare sky item, some gold and potions.</summary>
        private static void PlaceLootChest(int x, int G)
        {
            int c = WorldGen.PlaceChest(x, G - 2, TileID.Containers, false, 13);
            if (c < 0) return;
            var rand = WorldGen.genRand;
            var chest = Main.chest[c];
            int[] rare = { ItemID.Starfury, ItemID.LuckyHorseshoe, ItemID.ShinyRedBalloon };

            chest.item[0].SetDefaults(rare[rand.Next(rare.Length)]);
            chest.item[1].SetDefaults(ItemID.GoldCoin);
            chest.item[1].stack = rand.Next(3, 9);
            chest.item[2].SetDefaults(ItemID.LesserHealingPotion);
            chest.item[2].stack = rand.Next(3, 7);
        }

        // ================================================================== tile helpers

        private static void SetTile(int x, int y, ushort type)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile tile = Main.tile[x, y];
            tile.HasTile = true;
            tile.TileType = type;
            tile.LiquidAmount = 0;
        }

        private static void ClearTile(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile tile = Main.tile[x, y];
            tile.HasTile = false;
        }

        private static void SetWall(int x, int y, ushort type)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile tile = Main.tile[x, y];
            tile.WallType = type;
        }

        private static void SetWall(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile tile = Main.tile[x, y];
            tile.WallType = cur.Wall;
        }
    }
}
