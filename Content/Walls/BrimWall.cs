using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Walls
{
    public class BrimWall : ModWall
    {
        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = false;
            DustType = DustID.Torch;
            AddMapEntry(new Color(62, 14, 16));
        }

        public override void KillWall(int i, int j, ref bool fail) => fail |= ScriptureWorldSystem.CitiesUnbreakable;
        public override bool CanExplode(int i, int j) => !ScriptureWorldSystem.CitiesUnbreakable;
    }
}
