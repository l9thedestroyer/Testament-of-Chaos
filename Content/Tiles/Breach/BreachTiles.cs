using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Tiles.Breach
{
    /// <summary>Blocks of the Fallen City and the Hellbreach. Unlike the sky cities, these can be mined.</summary>
    public abstract class BreachBlock : ModTile
    {
        protected abstract Color MapColor { get; }

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;
            HitSound = SoundID.Tink;
            DustType = DustID.Stone;
            AddMapEntry(MapColor);
        }
    }

    public class FallenMarble : BreachBlock { protected override Color MapColor => new(184, 178, 160); }
    public class FallenGold : BreachBlock { protected override Color MapColor => new(190, 154, 70); }
    public class ScorchedRock : BreachBlock { protected override Color MapColor => new(72, 36, 34); }
    public class BreachEmber : BreachBlock
    {
        protected override Color MapColor => new(230, 100, 30);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            Main.tileLighted[Type] = true;
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.6f; g = 0.25f; b = 0.05f;
        }
    }
}
