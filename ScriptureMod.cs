using System.IO;
using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod
{
    /// <summary>The first byte of every packet this mod sends.</summary>
    public enum PacketType : byte
    {
        /// <summary>A client asking the server to open a gate.</summary>
        OpenGate,
        /// <summary>A teleport beam to show (client to server, then the server passes it to everyone else).</summary>
        Beam
    }

    public class ScriptureMod : Mod
    {
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            switch ((PacketType)reader.ReadByte())
            {
                case PacketType.OpenGate:
                {
                    bool hell = reader.ReadBoolean();
                    int x = reader.ReadInt32();
                    if (Main.netMode == NetmodeID.Server)
                        GateSystem.Open(hell, x);
                    break;
                }
                case PacketType.Beam:
                {
                    byte kind = reader.ReadByte();
                    float x = reader.ReadSingle();
                    float y = reader.ReadSingle();
                    if (Main.netMode == NetmodeID.Server)
                    {
                        // pass it on to everyone except the one who sent it (they already show it)
                        ModPacket packet = GetPacket();
                        packet.Write((byte)PacketType.Beam);
                        packet.Write(kind);
                        packet.Write(x);
                        packet.Write(y);
                        packet.Send(-1, whoAmI);
                    }
                    else
                        TeleportBeams.Spawn(kind, new Vector2(x, y));
                    break;
                }
            }
        }
    }
}
