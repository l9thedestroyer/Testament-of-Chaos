using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.NPCs;
using ScriptureMod.Content.NPCs.Enemies;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Enemies for the parts of Hell outside the city. Upper Hell is mostly open air, where the
    /// game rarely spawns anything by itself, so they are spawned here.
    /// </summary>
    public class HellSpawner : ModSystem
    {
        private const int Interval = 90;      // ticks between attempts
        private const int MaxNear = 6;        // enemies around each player

        private static int[] Flyers => new[]
            { ModContent.NPCType<BreachImp>(), ModContent.NPCType<BreachImp>(), NPCID.Demon, NPCID.Hellbat };

        private static int[] Walkers => new[]
            { ModContent.NPCType<CinderHusk>(), ModContent.NPCType<Hellhound>(), NPCID.LavaSlime, NPCID.FireImp };

        public override void PostUpdateNPCs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % Interval != 0 ||
                NPC.AnyNPCs(ModContent.NPCType<Content.NPCs.Bosses.Abaddon>()))
                return;

            foreach (Player player in Main.player)
            {
                if (!player.active || player.dead || player.townNPCs >= 3f) continue;

                int x = (int)(player.Center.X / 16f), y = (int)(player.Center.Y / 16f);
                if (!SpawnAreas.InHell(y) || SpawnAreas.InHellCity(x, y)) continue;
                if (CountNear(player) < MaxNear)
                    Spawn(player);
            }
        }

        private static int CountNear(Player player)
        {
            int[] flyers = Flyers, walkers = Walkers;
            int count = 0;
            foreach (NPC npc in Main.npc)
                if (npc.active && Vector2.Distance(npc.Center, player.Center) < 2500f &&
                    (System.Array.IndexOf(flyers, npc.type) >= 0 || System.Array.IndexOf(walkers, npc.type) >= 0))
                    count++;
            return count;
        }

        /// <summary>Just off one side of the screen, outside the city.</summary>
        private static void Spawn(Player player)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int side = Main.rand.NextBool() ? -1 : 1;
                int x = (int)((player.Center.X + side * Main.rand.Next(1050, 1400)) / 16f);
                int y = (int)(player.Center.Y / 16f) + Main.rand.Next(-28, 18);
                if (!WorldGen.InWorld(x, y, 50) || !SpawnAreas.InHell(y) || SpawnAreas.InHellCity(x, y)) continue;

                int[] pool;
                Point spot;
                if (Wanderer.FindFloor(x, y, y + 30, out spot))
                    pool = Walkers;
                else
                {
                    Vector2 at = new(x * 16, y * 16);
                    if (Main.tile[x, y].LiquidAmount > 0 || Collision.SolidCollision(at - new Vector2(24f), 48, 48))
                        continue;
                    spot = at.ToPoint();
                    pool = Flyers;
                }

                int index = NPC.NewNPC(new EntitySource_SpawnNPC(), spot.X, spot.Y, pool[Main.rand.Next(pool.Length)]);
                if (Main.netMode == NetmodeID.Server && index < Main.maxNPCs)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, index);
                return;
            }
        }
    }
}
