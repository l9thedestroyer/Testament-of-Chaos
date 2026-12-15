using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;

namespace ScriptureMod.Common.Systems
{
    /// <summary>One generated sky city. X/Y is the street-level centre; the capital (Zion) is index 0.</summary>
    public sealed class SkyCityInfo
    {
        public int X, Y, HalfW, Depth;
        public bool Capital;

        /// <summary>Left tile column of the waystone at the west / east gate, or -1 if the city has none.</summary>
        public int WayL = -1, WayR = -1;

        /// <summary>Centre tile column of this city's one waystone shrine (the middle of the island), or -1 in worlds from before 0.17.</summary>
        public int ShrineX = -1;

        /// <summary>Tile column (the warden's feet are centred on its left edge) where this city's Warden stands.</summary>
        public int WardenX = -1;
    }

    /// <summary>Hooks our custom world generation passes into the vanilla pass list.</summary>
    public class ScriptureWorldSystem : ModSystem
    {
        /// <summary>How many tiles tall the Underworld is (35% of a tall world, else 380).</summary>
        public static int UnderworldDepth => WorldLayout.HellDepth;
        public static int UnderworldTop => Main.maxTilesY - UnderworldDepth;

        /// <summary>Everything inside a sky city is unbreakable while this is true.</summary>
        public static bool CitiesUnbreakable = true;

        public static readonly List<SkyCityInfo> Cities = new();

        /// <summary>
        /// Tile y above which the sky is kept free of buildings: the Heaven biome / final boss zone goes here.
        /// </summary>
        public static int HeavenZoneBottomY;

        /// <summary>True if the tile is inside a sky city's protected area. Never active during world generation.</summary>
        public static bool InProtectedArea(int i, int j)
        {
            if (!CitiesUnbreakable || WorldGen.gen)
                return false;

            foreach (var c in Cities)
            {
                if (i >= c.X - c.HalfW - 6 && i <= c.X + c.HalfW + 6 &&
                    j >= c.Y - 95 && j <= c.Y + c.Depth + 14)
                    return true;
            }
            return false;
        }

        public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
        {
            // Remove vanilla sky islands (and their loot houses). Our cities are built as the very LAST
            // pass, so no later pass (vanilla or another mod) can grow trees, dirt or anything else in them.
            tasks.RemoveAll(t => t.Name == "Floating Islands" || t.Name == "Floating Island Houses");
            tasks.Add(new PassLegacy("Scripture: Sky Cities", SkyCities.Generate));
            if (WorldLayout.IsTall)
                tasks.Add(new PassLegacy("Scripture: City of Hell", HellCity.Generate));
            tasks.Add(new PassLegacy("Scripture: Fallen City and Hellbreach", BreachGen.Generate));

            // Tall worlds: move the land down to make room for Heaven and Hell.
            if (WorldLayout.IsTall)
            {
                int terrain = tasks.FindIndex(t => t.Name == "Terrain");
                if (terrain != -1)
                    tasks.Insert(terrain + 1, new PassLegacy("Scripture: World Layout", WorldLayout.ReshapeTerrain));
                else
                    Mod.Logger.Warn("No 'Terrain' pass found, so the Heaven/Hell layout was skipped.");

                int cities = tasks.FindIndex(t => t.Name == "Scripture: Sky Cities");
                tasks.Insert(cities, new PassLegacy("Scripture: Drain Hell", WorldLayout.DrainHell));
            }

            // Replace the vanilla Underworld entirely.
            int hell = tasks.FindIndex(t => t.Name == "Underworld");
            if (hell != -1)
            {
                var pit = new PassLegacy("Scripture: Reworked Underworld", ReworkedUnderworld.Generate);
                if (!WorldLayout.IsTall)
                    tasks[hell] = pit;
                else
                {
                    // Build Hell AFTER the Dungeon and Temple, so nothing of theirs can be left inside it.
                    tasks.RemoveAt(hell);
                    int after = Math.Max(tasks.FindIndex(t => t.Name == "Dungeon"),
                                         tasks.FindIndex(t => t.Name == "Jungle Temple"));
                    tasks.Insert(after != -1 ? after + 1 : hell, pit);
                }
            }

            // Make these passes treat the top of Hell as the bottom of the world.
            if (WorldLayout.IsTall)
                for (int i = 0; i < tasks.Count; i++)
                    if (tasks[i].Name is "Dungeon" or "Jungle Temple" or "Shimmer")
                        tasks[i] = WorldLayout.KeepAboveHell(tasks[i]);

            // Vanilla hellforge placement hangs without vanilla hell houses; use ours.
            int forge = tasks.FindIndex(t => t.Name == "Hellforge");
            if (forge != -1)
                tasks[forge] = new PassLegacy("Scripture: Hellforges", ReworkedUnderworld.PlaceHellforges);
        }

        public override void PreWorldGen() => Cities.Clear();

        // multiplayer clients need the city positions too (the backgrounds are placed from them)
        public override void NetSend(BinaryWriter writer)
        {
            writer.Write(Cities.Count);
            foreach (var c in Cities)
            {
                writer.Write(c.X); writer.Write(c.Y); writer.Write(c.HalfW); writer.Write(c.Depth); writer.Write(c.Capital);
                writer.Write(c.WayL); writer.Write(c.WayR); writer.Write(c.WardenX); writer.Write(c.ShrineX);
            }
        }

        public override void NetReceive(BinaryReader reader)
        {
            Cities.Clear();
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
                Cities.Add(new SkyCityInfo
                {
                    X = reader.ReadInt32(), Y = reader.ReadInt32(), HalfW = reader.ReadInt32(),
                    Depth = reader.ReadInt32(), Capital = reader.ReadBoolean(),
                    WayL = reader.ReadInt32(), WayR = reader.ReadInt32(), WardenX = reader.ReadInt32(),
                    ShrineX = reader.ReadInt32()
                });
        }

        public override void SaveWorldData(TagCompound tag)
        {
            var xs = new List<int>();
            var ys = new List<int>();
            var hw = new List<int>();
            var dp = new List<int>();
            var cap = new List<bool>();
            var wl = new List<int>();
            var wr = new List<int>();
            var wx = new List<int>();
            var sh = new List<int>();
            foreach (var c in Cities)
            {
                xs.Add(c.X); ys.Add(c.Y); hw.Add(c.HalfW); dp.Add(c.Depth); cap.Add(c.Capital);
                wl.Add(c.WayL); wr.Add(c.WayR); wx.Add(c.WardenX); sh.Add(c.ShrineX);
            }
            tag["cityWayL"] = wl;
            tag["cityWayR"] = wr;
            tag["cityWardenX"] = wx;
            tag["cityShrineX"] = sh;
            tag["cityX"] = xs;
            tag["cityY"] = ys;
            tag["cityHalfW"] = hw;
            tag["cityDepth"] = dp;
            tag["cityCapital"] = cap;
            tag["heavenBottomY"] = HeavenZoneBottomY;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            Cities.Clear();
            var xs = tag.GetList<int>("cityX");
            var ys = tag.GetList<int>("cityY");
            var hw = tag.GetList<int>("cityHalfW");
            var dp = tag.GetList<int>("cityDepth");
            var cap = tag.GetList<bool>("cityCapital");
            var wl = tag.GetList<int>("cityWayL");
            var wr = tag.GetList<int>("cityWayR");
            var wx = tag.GetList<int>("cityWardenX");
            var sh = tag.GetList<int>("cityShrineX");
            HeavenZoneBottomY = tag.ContainsKey("heavenBottomY") ? tag.GetInt("heavenBottomY") : 0;
            for (int i = 0; i < xs.Count && i < ys.Count && i < hw.Count && i < dp.Count; i++)
            {
                Cities.Add(new SkyCityInfo
                {
                    X = xs[i], Y = ys[i], HalfW = hw[i], Depth = dp[i],
                    Capital = i < cap.Count && cap[i],
                    WayL = i < wl.Count ? wl[i] : -1,
                    WayR = i < wr.Count ? wr[i] : -1,
                    WardenX = i < wx.Count ? wx[i] : -1,
                    ShrineX = i < sh.Count ? sh[i] : -1
                });
            }
        }
    }
}
