using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.NPCs;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Keeps angels on the sky cities that are near a player.</summary>
    public class AngelSystem : ModSystem
    {
        private const int MaxAngels = 30;          // in the whole world at once
        private const int TripRange = 1200;        // tiles an angel will fly to another island

        public override void PostUpdateNPCs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % 30 != 0)
                return;

            var cities = ScriptureWorldSystem.Cities;
            int type = ModContent.NPCType<Angel>();
            var home = new int[cities.Count];
            int total = 0;

            foreach (NPC npc in Main.npc)
            {
                if (!npc.active || npc.type != type) continue;

                // leave quietly once everyone is far away
                if (!Main.player.Any(p => p.active && Vector2.Distance(p.Center, npc.Center) < 6000f))
                {
                    npc.active = false;
                    if (Main.netMode == NetmodeID.Server)
                        NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
                    continue;
                }

                int city = (int)npc.ai[0];
                if (city >= 0 && city < cities.Count) home[city]++;
                total++;
            }

            for (int i = 0; i < cities.Count && total < MaxAngels; i++)
            {
                SkyCityInfo c = cities[i];
                int wanted = c.Capital ? 7 : c.HalfW >= 70 ? 4 : c.HalfW >= 48 ? 3 : 2;
                if (home[i] >= wanted || !PlayerNear(c)) continue;

                Point at = SpotAround(c);
                int index = NPC.NewNPC(new EntitySource_SpawnNPC(), at.X, at.Y, type, 0, i);
                if (index >= Main.maxNPCs) return;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, index);
                total++;
            }
        }

        private static bool PlayerNear(SkyCityInfo c) =>
            Main.player.Any(p => p.active &&
                Math.Abs(p.Center.X - c.X * 16f) < c.HalfW * 16f + 1500f &&
                Math.Abs(p.Center.Y - c.Y * 16f) < 1500f);

        /// <summary>A point in the air around an island, in world pixels. Often low enough to walk past.</summary>
        public static Point SpotAround(SkyCityInfo c)
        {
            int height = Main.rand.NextBool() ? Main.rand.Next(2, 6) : Main.rand.Next(6, 40);
            int x = c.X + Main.rand.Next(-c.HalfW, c.HalfW + 1);
            return new Point(x * 16, (c.Y - height) * 16);
        }

        /// <summary>One of the three closest islands within flying range, or -1.</summary>
        public static int NeighbourOf(int city)
        {
            var cities = ScriptureWorldSystem.Cities;
            SkyCityInfo from = cities[city];
            int[] near = Enumerable.Range(0, cities.Count)
                .Where(i => i != city &&
                            Math.Abs(cities[i].X - from.X) < TripRange &&
                            Math.Abs(cities[i].Y - from.Y) < 450)
                .OrderBy(i => Math.Abs(cities[i].X - from.X) + Math.Abs(cities[i].Y - from.Y))
                .Take(3).ToArray();
            return near.Length == 0 ? -1 : near[Main.rand.Next(near.Length)];
        }
    }
}
