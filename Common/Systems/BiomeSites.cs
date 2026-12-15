using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ScriptureMod.Content.Tiles.Breach;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Where the Fallen City and the Hellbreach are, so the stretch between them can be found.
    /// Worked out from the world's blocks the first time it is needed, which also covers older worlds.
    /// </summary>
    public class BiomeSites : ModSystem
    {
        public static int FallenX, HellX;
        private const int FallenHalf = 180, HellHalf = 90;
        private static bool searched;

        public static bool Known => FallenX > 0 && HellX > 0;

        /// <summary>On the surface, outside both biomes and somewhere between them.</summary>
        public static bool Between(Player player)
        {
            if (!Known) return false;
            int x = (int)(player.Center.X / 16f), y = (int)(player.Center.Y / 16f);
            int left = FallenX < HellX ? FallenX + FallenHalf : HellX + HellHalf;
            int right = FallenX < HellX ? HellX - HellHalf : FallenX - FallenHalf;
            bool surface = y < Main.worldSurface + 30 && (!WorldLayout.IsTall || y > GateSystem.HeavenGateY);
            return surface && x > left && x < right;
        }

        public override void ClearWorld()
        {
            FallenX = HellX = 0;
            searched = false;
        }

        public override void PostUpdateWorld()
        {
            if (searched || Known) return;
            searched = true;

            int marble = ModContent.TileType<FallenMarble>(), scorched = ModContent.TileType<ScorchedRock>();
            long fallenSum = 0, hellSum = 0;
            int fallenCount = 0, hellCount = 0;
            int bottom = Main.maxTilesY - WorldLayout.HellDepth;
            for (int x = 0; x < Main.maxTilesX; x += 4)
                for (int y = 0; y < bottom; y += 4)
                {
                    Tile t = Main.tile[x, y];
                    if (!t.HasTile) continue;
                    if (t.TileType == marble) { fallenSum += x; fallenCount++; }
                    else if (t.TileType == scorched) { hellSum += x; hellCount++; }
                }

            if (fallenCount > 100) FallenX = (int)(fallenSum / fallenCount);
            if (hellCount > 100) HellX = (int)(hellSum / hellCount);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (!Known) return;
            tag["fallenX"] = FallenX;
            tag["hellX"] = HellX;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            FallenX = tag.GetInt("fallenX");
            HellX = tag.GetInt("hellX");
        }

        public override void NetSend(BinaryWriter writer)
        {
            writer.Write(FallenX);
            writer.Write(HellX);
        }

        public override void NetReceive(BinaryReader reader)
        {
            FallenX = reader.ReadInt32();
            HellX = reader.ReadInt32();
        }
    }
}
