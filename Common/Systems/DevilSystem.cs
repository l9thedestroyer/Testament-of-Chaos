using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.NPCs;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Keeps a few devils prowling near any player who is in Hell.</summary>
    public class DevilSystem : ModSystem
    {
        private const int PerPlayer = 8;
        private const int MaxDevils = 30;

        public override void PostUpdateNPCs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % 60 != 0)
                return;

            int type = ModContent.NPCType<Devil>();
            int total = 0;
            foreach (NPC npc in Main.npc)
            {
                if (!npc.active || npc.type != type) continue;
                if (Main.player.Any(p => p.active && Vector2.Distance(p.Center, npc.Center) < 4000f))
                {
                    total++;
                    continue;
                }
                npc.active = false;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
            }

            foreach (Player player in Main.player)
            {
                if (total >= MaxDevils) return;
                if (!player.active || player.dead || !SpawnAreas.InHell((int)(player.Center.Y / 16f))) continue;
                if (Main.npc.Count(n => n.active && n.type == type &&
                                        Vector2.Distance(n.Center, player.Center) < 2500f) >= PerPlayer) continue;
                if (Spawn(player, type)) total++;
            }
        }

        /// <summary>Just off screen: on a floor if there is one, or on the wing out in the open.</summary>
        private static bool Spawn(Player player, int type)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int side = Main.rand.NextBool() ? -1 : 1;
                int x = (int)((player.Center.X + side * Main.rand.Next(1000, 1500)) / 16f);
                int y = (int)(player.Center.Y / 16f) + Main.rand.Next(-30, 20);
                if (!WorldGen.InWorld(x, y, 50) || !SpawnAreas.InHell(y)) continue;
                if (!Wanderer.FindFloor(x, y, y + 30, out Point spot))
                {
                    // nothing to stand on: between the districts they arrive flying
                    if (SpawnAreas.InHellCity(x, y) || Main.tile[x, y].HasTile) continue;
                    spot = new Point(x * 16 + 8, y * 16);
                }

                int index = NPC.NewNPC(new EntitySource_SpawnNPC(), spot.X, spot.Y, type);
                if (index >= Main.maxNPCs) return false;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, index);
                return true;
            }
            return false;
        }
    }
}
