using System;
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
    /// Tall worlds only. Fills upper Hell (the cavern-coloured area) with a city built on
    /// stacked levels, and raises the Devil's Sanctum in the true Underworld below it.
    /// </summary>
    public static class HellCity
    {
        private const int LevelGap = 220;
        private const int Scatter = 55;     // how far a district can sit above or below its level
        private static ushort rock, brick, roof, ember, wall;

        public static void Generate(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Building the City of Hell";
            rock = (ushort)ModContent.TileType<BrimRock>();
            brick = (ushort)ModContent.TileType<BrimBrick>();
            roof = (ushort)ModContent.TileType<BrimRoof>();
            ember = (ushort)ModContent.TileType<BrimEmber>();
            wall = (ushort)ModContent.WallType<BrimWall>();

            var rand = WorldGen.genRand;
            int top = WorldLayout.HellTop;
            int first = top + 160;
            int last = Main.maxTilesY - 300;          // the city ends above the true Underworld
            int width = Main.maxTilesX;

            for (int level = first; level <= last; level += LevelGap)
            {
                int x = 40 + rand.Next(260);
                while (x < width - 150)
                {
                    int len = Math.Min(rand.Next(50, 130), width - 60 - x);
                    int y = level + rand.Next(-Scatter, Scatter + 1);
                    District(x, y, len);

                    // ropes: down from Hell's barrier to the top level, and from each level to the next
                    if (level == first) Rope(x + 1, top + 4, y - 1);
                    Rope(x + len + 1, y - 2, Math.Min(y + LevelGap + 130, Main.maxTilesY - 250));

                    x += len + rand.Next(130, 320);
                }
                progress.Set(0.9f * (level - first) / Math.Max(1, last - first));
            }

            Sanctum(width / 2, Main.maxTilesY - 90);

            for (int x = 10; x < width - 10; x++)
                for (int y = top + 4; y < Main.maxTilesY - 10; y++)
                {
                    WorldGen.SquareTileFrame(x, y, true);
                    WorldGen.SquareWallFrame(x, y, true);
                }
        }

        // ------------------------------------------------------------------ city

        /// <summary>A rock platform with a hanging underside and a row of buildings.</summary>
        private static void District(int x0, int G, int len)
        {
            var rand = WorldGen.genRand;
            for (int i = 0; i < len; i++)
            {
                double t = 1.0 - Math.Pow(2.0 * i / len - 1.0, 2);
                int depth = 3 + (int)(18 * Math.Sqrt(Math.Max(0, t))) + rand.Next(3);
                Set(x0 + i, G, brick);
                for (int d = 1; d <= depth; d++) Set(x0 + i, G + d, rock);
                if (rand.NextBool(22)) Set(x0 + i, G + depth, ember);
            }

            int cursor = x0 + 6;
            while (true)
            {
                bool tower = rand.NextBool(3);
                int w = tower ? rand.Next(9, 14) : rand.Next(11, 22);
                int h = tower ? rand.Next(30, 70) : rand.Next(8, 15);
                if (cursor + w > x0 + len - 6) break;

                Building(cursor, cursor + w - 1, G, h, tower);
                int gap = rand.Next(5, 11);
                if (gap >= 7 && cursor + w + gap < x0 + len - 6) Brazier(cursor + w + gap / 2, G);
                cursor += w + gap;
            }
        }

        private static void Building(int x0, int x1, int G, int h, bool spire)
        {
            var rand = WorldGen.genRand;
            Box(x0, x1, G, h);
            int mid = (x0 + x1) / 2;

            // floors every 9 tiles with a gap on alternating sides
            int n = 0;
            for (int r = 9; r < h - 3; r += 9, n++)
            {
                for (int x = x0 + 1; x < x1; x++)
                    if (n % 2 == 0 ? x > x0 + 3 : x < x1 - 3) Set(x, G - r, brick);
                Torch(mid, G - r - 4);
            }

            // glowing windows in the outer walls
            for (int r = 7; r < h - 2; r += 9)
            {
                Set(x0, G - r, ember);
                Set(x1, G - r, ember);
            }

            Door(x0, G);
            Door(x1, G);
            WorldGen.PlaceTile(mid, G - 1, TileID.Tables, true, false, -1, 13);
            Torch(mid, G - 5);
            if (rand.NextBool(30)) Chest(x1 - 3, G);

            int y = Roof(x0, x1, G - h - 2, spire ? 1 : 2);
            int horn = spire ? 7 : 3;
            for (int i = 1; i <= horn; i++) Set(mid, y - i, roof);
            Set(mid, y - horn - 1, ember);
        }

        private static void Brazier(int x, int G)
        {
            for (int k = 1; k <= 3; k++) Set(x, G - k, roof);
            Set(x, G - 4, ember);
        }

        private static void Rope(int x, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                if (!WorldGen.InWorld(x, y, 10) || Main.tile[x, y].HasTile) break;
                Set(x, y, TileID.Rope);
            }
        }

        // ------------------------------------------------------------------ the Devil's Sanctum

        private static void Sanctum(int cx, int G)
        {
            const int Half = 90, Height = 55;

            // clear spires and lava out of the way
            for (int x = cx - Half - 40; x <= cx + Half + 40; x++)
                for (int y = G - 105; y < G; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                }

            // plinth down to the bottom of the world
            for (int y = G; y < Main.maxTilesY - 10; y++)
            {
                int half = Half + 14 + (y - G) / 3;
                for (int x = cx - half; x <= cx + half; x++) Set(x, y, y == G ? brick : rock);
            }

            Box(cx - Half, cx + Half, G, Height);
            Door(cx - Half, G);
            Door(cx + Half, G);
            int apex = Roof(cx - Half, cx + Half, G - Height - 2, 6);

            // pillars with torches down the great hall, open at floor level so you can walk through
            for (int dx = -72; dx <= 72; dx += 18)
            {
                if (Math.Abs(dx) < 20) continue;
                for (int y = G - Height; y <= G - 9; y++) Set(cx + dx, y, roof);
                Set(cx + dx, G - 9, ember);
                Torch(cx + dx + 1, G - 14);
                Torch(cx + dx - 1, G - 30);
            }

            // stepped dais
            for (int step = 0; step < 4; step++)
                for (int dx = -16 + step * 3; dx <= 16 - step * 3; dx++)
                    Set(cx + dx, G - 1 - step, step == 3 ? ember : brick);

            // the arch is background wall, so you can walk in front of it
            ushort frame = (ushort)ModContent.WallType<SanctumFrameWall>();
            ushort glow = (ushort)ModContent.WallType<SanctumEmberWall>();
            for (int y = G - 18; y <= G - 5; y++)
            {
                SetWall(cx - 3, y, frame);
                SetWall(cx + 3, y, frame);
            }
            for (int dx = -3; dx <= 3; dx++) SetWall(cx + dx, G - 18, frame);
            SetWall(cx - 3, G - 19, glow);
            SetWall(cx + 3, G - 19, glow);
            for (int dx = -10; dx <= 10; dx += 5) Torch(cx + dx, G - 24);

            // the Devil's shrine, on top of the dais under the arch
            SacredFurniture.Stamp<HellShrine>(cx - 2, G - 8);

            Chest(cx - 24, G);
            Chest(cx + 23, G);
            Chest(cx - 80, G);
            Chest(cx + 79, G);

            // two great horns above the roof
            for (int i = 0; i < 22; i++)
                for (int t = 0; t < Math.Max(1, 6 - i / 4); t++)
                {
                    int off = 12 + i * i / 22 + t;
                    Set(cx - off, apex + 6 - i, roof);
                    Set(cx + off, apex + 6 - i, roof);
                }
        }

        // ------------------------------------------------------------------ pieces

        private static void Box(int x0, int x1, int G, int h)
        {
            for (int x = x0; x <= x1; x++)
            {
                Set(x, G, brick);
                for (int y = G - h - 1; y < G; y++)
                {
                    if (x == x0 || x == x1 || y == G - h - 1) { Set(x, y, brick); continue; }
                    if (!WorldGen.InWorld(x, y, 10)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.LiquidAmount = 0;
                    t.WallType = wall;
                }
            }
        }

        private static int Roof(int x0, int x1, int baseY, int shrink)
        {
            int y = baseY;
            for (int k = 0; x0 - 1 + k * shrink <= x1 + 1 - k * shrink; k++, y--)
                for (int x = x0 - 1 + k * shrink; x <= x1 + 1 - k * shrink; x++)
                    Set(x, y, roof);
            return y + 1;
        }

        private static void Door(int x, int G)
        {
            for (int dy = 1; dy <= 3; dy++)
            {
                Tile t = Main.tile[x, G - dy];
                t.HasTile = false;
            }
            WorldGen.PlaceDoor(x, G - 2, TileID.ClosedDoor, 19);   // obsidian door
        }

        private static void Torch(int x, int y) =>
            WorldGen.PlaceTile(x, y, TileID.Torches, true, true, -1, TorchID.Red);

        private static void Chest(int x, int G)
        {
            int c = WorldGen.PlaceChest(x, G - 1, TileID.Containers, false, 3);   // shadow chest
            if (c < 0) return;
            var rand = WorldGen.genRand;
            var chest = Main.chest[c];
            int[] rare = { ItemID.Flamelash, ItemID.FlowerofFire, ItemID.Sunfury, ItemID.DarkLance, ItemID.HellwingBow };
            chest.item[0].SetDefaults(rare[rand.Next(rare.Length)]);
            chest.item[1].SetDefaults(ItemID.GoldCoin);
            chest.item[1].stack = rand.Next(5, 13);
            chest.item[2].SetDefaults(ItemID.HealingPotion);
            chest.item[2].stack = rand.Next(3, 8);
        }

        private static void SetWall(int x, int y, ushort type)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile t = Main.tile[x, y];
            t.WallType = type;
        }

        private static void Set(int x, int y, ushort type)
        {
            if (!WorldGen.InWorld(x, y, 10)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = type;
            t.Slope = SlopeType.Solid;
            t.IsHalfBlock = false;
            t.LiquidAmount = 0;
        }
    }
}
