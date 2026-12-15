using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Walls
{
    /// <summary>Background walls for city buildings. No item, and counted as valid housing walls.</summary>
    public abstract class SkyWall : ModWall
    {
        protected abstract Color MapColor { get; }

        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = true;
            DustType = DustID.Stone;
            AddMapEntry(MapColor);
        }
    }

    public class ZionWall : SkyWall { protected override Color MapColor => new(190, 178, 150); }
    public class CityWall : SkyWall { protected override Color MapColor => new(130, 148, 178); }
}
