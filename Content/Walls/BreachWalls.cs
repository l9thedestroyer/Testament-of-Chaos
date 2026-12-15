using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Walls
{
    public class FallenWall : ModWall
    {
        public override void SetStaticDefaults() => AddMapEntry(new Color(100, 96, 88));
    }

    public class ScorchedWall : ModWall
    {
        public override void SetStaticDefaults() => AddMapEntry(new Color(40, 18, 16));
    }
}
