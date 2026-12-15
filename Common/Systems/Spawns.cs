using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Where Heaven and Hell are, for spawning.</summary>
    public static class SpawnAreas
    {
        public static bool InCity(int x, int y)
        {
            foreach (var c in ScriptureWorldSystem.Cities)
                if (x >= c.X - c.HalfW - 20 && x <= c.X + c.HalfW + 20 &&
                    y >= c.Y - 100 && y <= c.Y + c.Depth + 4)
                    return true;
            return false;
        }

        /// <summary>Tall worlds have a Heaven band; smaller ones only have the usual sky layer.</summary>
        public static bool InHeaven(int y) =>
            WorldLayout.IsTall ? y < WorldLayout.HeavenBottom : y < Main.worldSurface * 0.35;

        public static bool InHell(int y) => y >= ScriptureWorldSystem.UnderworldTop;

        /// <summary>Is there any of the City of Hell, or the Sanctum, close to this spot?</summary>
        public static bool InHellCity(int x, int y)
        {
            int wall = ModContent.WallType<Content.Walls.BrimWall>();
            for (int i = x - 18; i <= x + 18; i += 3)
                for (int j = y - 24; j <= y + 24; j += 3)
                {
                    if (!WorldGen.InWorld(i, j, 10)) continue;
                    Tile t = Main.tile[i, j];
                    if (t.WallType == wall || (t.HasTile && IsCityBlock(t.TileType))) return true;
                }
            return false;
        }

        private static bool IsCityBlock(int type) =>
            type == ModContent.TileType<Content.Tiles.BrimRock>() || type == ModContent.TileType<Content.Tiles.BrimBrick>() ||
            type == ModContent.TileType<Content.Tiles.BrimRoof>() || type == ModContent.TileType<Content.Tiles.BrimEmber>();
    }

    /// <summary>Turns off the game's own spawning in Hell, Heaven and the sky cities.</summary>
    public class AreaSpawnRules : GlobalNPC
    {
        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            int x = spawnInfo.SpawnTileX, y = spawnInfo.SpawnTileY;
            int playerY = (int)(spawnInfo.Player.Center.Y / 16f);

            bool sealedOff = SpawnAreas.InHell(y) || SpawnAreas.InHell(playerY) || SpawnAreas.InHeaven(y);
            bool breach = spawnInfo.Player.InModBiome<Content.Biomes.FallenCity>() ||
                          spawnInfo.Player.InModBiome<Content.Biomes.Hellbreach>();

            if (breach && !SpawnAreas.InCity(x, y))
            {
                // the two falling biomes keep their own enemies at any height
                if (sealedOff) pool.Remove(0);
                else if (pool.ContainsKey(0)) pool[0] = 0.15f;
            }
            else if (sealedOff || SpawnAreas.InCity(x, y))
                pool.Clear();
        }
    }

    /// <summary>
    /// Harpies and Wyverns for the open sky. The game mostly spawns enemies on solid ground,
    /// which open Heaven does not have, so these are spawned in the air here.
    /// </summary>
    public class HeavenSpawner : ModSystem
    {
        private const int Interval = 120;     // ticks between attempts (2 seconds)
        private const int MaxHarpies = 4;     // near each player
        private const int WyvernOdds = 15;    // 1 in this many attempts, Expert and Master only

        private const int GateWave = 2;       // Harpies that attack as soon as you pass Heaven's gate

        private readonly bool[] wasBelowGate = new bool[Main.maxPlayers];

        public override void ClearWorld() => System.Array.Clear(wasBelowGate);

        /// <summary>Attacks start the moment a player climbs through the gate, without waiting for the timer.</summary>
        private void CheckGate()
        {
            if (!GateSystem.HasGates) return;

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player player = Main.player[i];
                if (!player.active || player.dead) continue;

                int x = (int)(player.Center.X / 16f), y = (int)(player.Center.Y / 16f);
                if (y >= GateSystem.HeavenGateY)
                    wasBelowGate[i] = true;
                else if (wasBelowGate[i] && GateSystem.HeavenOpen)
                {
                    wasBelowGate[i] = false;
                    if (SpawnAreas.InCity(x, y)) continue;
                    for (int n = 0; n < GateWave; n++)
                        Spawn(player, NPCID.Harpy);
                }
            }
        }

        public override void PostUpdateNPCs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            CheckGate();
            if (Main.GameUpdateCount % Interval != 0)
                return;

            foreach (Player player in Main.player)
            {
                if (!player.active || player.dead) continue;

                int x = (int)(player.Center.X / 16f), y = (int)(player.Center.Y / 16f);
                if (!SpawnAreas.InHeaven(y) || SpawnAreas.InCity(x, y)) continue;

                if (Main.expertMode && Main.rand.NextBool(WyvernOdds) && !NPC.AnyNPCs(NPCID.WyvernHead))
                    Spawn(player, NPCID.WyvernHead);
                else if (CountHarpies(player) < MaxHarpies && Main.rand.NextBool(2))
                    Spawn(player, NPCID.Harpy);
            }
        }

        private static int CountHarpies(Player player)
        {
            int count = 0;
            foreach (NPC npc in Main.npc)
                if (npc.active && npc.type == NPCID.Harpy && Vector2.Distance(npc.Center, player.Center) < 2500f)
                    count++;
            return count;
        }

        /// <summary>Spawns just off one side of the screen, in open air outside every city.</summary>
        private static void Spawn(Player player, int type)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int side = Main.rand.NextBool() ? -1 : 1;
                Vector2 at = player.Center + new Vector2(side * Main.rand.Next(1050, 1300), Main.rand.Next(-450, 250));
                int x = (int)(at.X / 16f), y = (int)(at.Y / 16f);

                if (!WorldGen.InWorld(x, y, 40) || !SpawnAreas.InHeaven(y) || SpawnAreas.InCity(x, y) ||
                    Collision.SolidCollision(at - new Vector2(24f), 48, 48))
                    continue;

                int index = NPC.NewNPC(new EntitySource_SpawnNPC(), (int)at.X, (int)at.Y, type);
                if (Main.netMode == NetmodeID.Server && index < Main.maxNPCs)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, index);
                return;
            }
        }
    }
}
