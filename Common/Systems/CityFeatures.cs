using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Tiles;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Places the Fountain of Ambrosia (Zion's cathedral) and ONE Celestial Waystone per sky city, on a little shrine
    /// of its own in an open plaza (the middle of the island; Zion's is just west of its west bell tower).
    /// New cities get the plaza reserved while they are built. Cities from older worlds have the plaza cleared
    /// (any building it touches is taken down whole), and every old waystone is removed first, so a city can
    /// never end up with two. WaystoneSystem runs this once for those worlds.
    /// </summary>
    public static class CityFeatures
    {
        // columns the plaza covers in the city being placed (the fountains keep out of them)
        private static int plazaL, plazaR;

        public static void PlaceAll(bool fountains)
        {
            foreach (SkyCityInfo c in ScriptureWorldSystem.Cities)
                PlaceCity(c, fountains);
        }

        public static void PlaceCity(SkyCityInfo c, bool fountains)
        {
            int G = c.Y;            // street level: the ground row
            int sx = SkyCities.ShrineCenter(c.X, c.HalfW, c.Capital);
            plazaL = sx - SkyCities.PlazaHalf - 1;
            plazaR = sx + SkyCities.PlazaHalf + 1;

            PlaceShrine(c, G, sx);
            if (c.Capital && fountains) PlaceFountains(c, G);
        }

        // ------------------------------------------------------------------ fountain

        private static void PlaceFountains(SkyCityInfo c, int G)
        {
            const int w = 5, h = 4;
            int cathHalf = Math.Clamp((int)(c.HalfW * 0.28), 24, 80);

            // one on each side of the altar, inside the cathedral
            for (int side = -1; side <= 1; side += 2)
            {
                bool done = false;
                for (int off = 7; off <= cathHalf - 4 && !done; off++)
                    done = TryPlace<AmbrosiaFountain>(G, side > 0 ? c.X + off : c.X - off - (w - 1), w, h);

                // a crowded or very small hall: anywhere along the street instead
                for (int off = cathHalf + 2; off <= c.HalfW - 8 && !done; off++)
                    done = TryPlace<AmbrosiaFountain>(G, side > 0 ? c.X + off : c.X - off - (w - 1), w, h);
            }
        }

        // ------------------------------------------------------------------ the waystone shrine and the warden

        private static void PlaceShrine(SkyCityInfo c, int G, int sx)
        {
            // 1. no waystone survives anywhere in the city (old gate waystones, duplicates from earlier runs)
            RemoveWaystones(c, G);

            // 2. an open plaza (a no-op in a freshly built city: it was left empty)
            ClearPlaza(c, G, sx, out int a, out int b);

            // 3. the shrine, with the one waystone in it
            SkyCities.BuildShrine(sx, G, c.Capital);

            c.ShrineX = sx;
            c.WayL = sx - 1;        // left column of the waystone
            c.WayR = -1;            // there is no second one
            c.WardenX = sx + 3;     // the Warden stands right beside it (his feet are centred on this column's left edge)

            Sync(Math.Min(a, sx - 10), G - 101, Math.Max(b, sx + 10), G + 2);
        }

        /// <summary>Removes every Celestial Waystone tile in the city's street band.</summary>
        private static void RemoveWaystones(SkyCityInfo c, int G)
        {
            ushort type = (ushort)ModContent.TileType<CelestialWaystone>();
            int x0 = c.X - c.HalfW - 8, x1 = c.X + c.HalfW + 8;
            int lo = int.MaxValue, hi = int.MinValue;

            for (int x = x0; x <= x1; x++)
                for (int y = G - 12; y <= G; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10)) continue;
                    Tile t = Main.tile[x, y];
                    if (!t.HasTile || t.TileType != type) continue;
                    t.HasTile = false;
                    lo = Math.Min(lo, x);
                    hi = Math.Max(hi, x);
                }

            if (lo <= hi) Sync(lo, G - 12, hi, G);
        }

        /// <summary>True if anything but a torch stands in this column above the street.</summary>
        private static bool ColumnBuilt(int G, int x)
        {
            for (int y = G - 100; y < G; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) continue;
                Tile t = Main.tile[x, y];
                if (t.HasTile && t.TileType != TileID.Torches) return true;
            }
            return false;
        }

        /// <summary>
        /// Clears the plaza around the shrine. If a building sticks into it, the plaza grows until it has taken
        /// the whole building in, so no half a house is left standing.
        /// </summary>
        private static void ClearPlaza(SkyCityInfo c, int G, int sx, out int a, out int b)
        {
            int lo = c.X - c.HalfW + 2, hi = c.X + c.HalfW - 2;
            a = sx - SkyCities.PlazaHalf;
            b = sx + SkyCities.PlazaHalf;

            bool grow = true;
            while (grow)
            {
                grow = false;
                if (a > lo && ColumnBuilt(G, a)) { a--; grow = true; }
                if (b < hi && ColumnBuilt(G, b)) { b++; grow = true; }
            }

            for (int x = a; x <= b; x++)
                for (int y = G - 100; y < G; y++)
                {
                    if (!WorldGen.InWorld(x, y, 10)) continue;
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && t.TileType == TileID.Containers) RemoveChest(x, y);
                    t.HasTile = false;
                    t.WallType = 0;
                }
        }

        /// <summary>Takes a chest's contents and its entry out of the world's chest list before its tiles go.</summary>
        private static void RemoveChest(int x, int y)
        {
            Tile t = Main.tile[x, y];
            int left = x - (t.TileFrameX / 18) % 2;
            int top = y - (t.TileFrameY / 18) % 2;
            int index = Chest.FindChest(left, top);
            if (index < 0 || Main.chest[index] == null) return;
            for (int i = 0; i < Chest.maxItems; i++) Main.chest[index].item[i].TurnToAir();
            Chest.DestroyChest(left, top);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Tells the players about changed tiles (dedicated server, after the world exists).</summary>
        private static void Sync(int x0, int y0, int x1, int y1)
        {
            if (Main.netMode != NetmodeID.Server || WorldGen.gen) return;
            for (int x = x0; x <= x1; x += 16)
                for (int y = y0; y <= y1; y += 16)
                    NetMessage.SendTileSquare(-1, x, y, Math.Min(16, x1 - x + 1), Math.Min(16, y1 - y + 1));
        }

        /// <summary>Stamps T with its left edge at x if the ground is solid and the space above it empty.</summary>
        private static bool TryPlace<T>(int G, int x, int w, int h)
            where T : SacredFurniture
        {
            if (x + w - 1 >= plazaL && x <= plazaR) return false;      // never inside the waystone's plaza
            if (!Free(G, x, w, h)) return false;

            SacredFurniture.Stamp<T>(x, G - h);
            if (Main.netMode == NetmodeID.Server && !WorldGen.gen)
                NetMessage.SendTileSquare(-1, x, G - h, w, h);
            return true;
        }

        /// <summary>Solid ground under all w columns, and nothing but air in the h rows above them.</summary>
        private static bool Free(int G, int x, int w, int h)
        {
            for (int dx = 0; dx < w; dx++)
            {
                if (!WorldGen.InWorld(x + dx, G - h, 10)) return false;
                Tile floor = Main.tile[x + dx, G];
                if (!floor.HasTile || !Main.tileSolid[floor.TileType]) return false;
                for (int dy = 1; dy <= h; dy++)
                    if (Main.tile[x + dx, G - dy].HasTile) return false;
            }
            return true;
        }
    }
}
