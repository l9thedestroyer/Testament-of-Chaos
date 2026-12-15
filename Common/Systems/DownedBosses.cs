using System.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Which bosses have been beaten in this world.</summary>
    public class DownedBosses : ModSystem
    {
        public static bool Ophanim, Abaddon, Scribes;

        public override void ClearWorld() => Ophanim = Abaddon = Scribes = false;

        public override void SaveWorldData(TagCompound tag)
        {
            if (Ophanim) tag["downedOphanim"] = true;
            if (Abaddon) tag["downedAbaddon"] = true;
            if (Scribes) tag["downedScribes"] = true;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            Ophanim = tag.ContainsKey("downedOphanim");
            Abaddon = tag.ContainsKey("downedAbaddon");
            Scribes = tag.ContainsKey("downedScribes");
        }

        public override void NetSend(BinaryWriter writer)
        {
            writer.Write(Ophanim);
            writer.Write(Abaddon);
            writer.Write(Scribes);
        }

        public override void NetReceive(BinaryReader reader)
        {
            Ophanim = reader.ReadBoolean();
            Abaddon = reader.ReadBoolean();
            Scribes = reader.ReadBoolean();
        }
    }
}
