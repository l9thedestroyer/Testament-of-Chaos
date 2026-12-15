using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Tiles
{
    /// <summary>
    /// Base for every block used in the sky cities. These have no item, so they can never be
    /// picked up or crafted with. Protection against mining lives in CityProtection (Common/Systems).
    /// </summary>
    public abstract class SkyTile : ModTile
    {
        protected abstract Color MapColor { get; }
        protected virtual int DustId => DustID.Stone;

        /// <summary>Thick islands and roofs go pitch black if they block light, so those let it through.</summary>
        protected virtual bool BlocksLight => true;

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = BlocksLight;
            DustType = DustId;
            HitSound = SoundID.Tink;
            AddMapEntry(MapColor);
        }
    }

    // ---------------------------------------------------------------- Zion (capital): warm white and gold
    public class ZionCloud : SkyTile { protected override Color MapColor => new(244, 236, 214); protected override bool BlocksLight => false; }
    public class ZionStone : SkyTile { protected override Color MapColor => new(200, 182, 142); protected override bool BlocksLight => false; }
    public class ZionMarble : SkyTile { protected override Color MapColor => new(236, 236, 244); }
    public class ZionGold : SkyTile
    {
        protected override Color MapColor => new(232, 190, 70);
        protected override int DustId => DustID.Gold;
        protected override bool BlocksLight => false;
    }

    // ---------------------------------------------------------------- Sky cities: pearl, slate and teal
    public class CityCloud : SkyTile
    {
        protected override Color MapColor => new(226, 238, 252);
        protected override bool BlocksLight => false;
        public override bool CanKillTile(int i, int j, ref bool blockDamaged) => !ScriptureWorldSystem.CitiesUnbreakable;
        public override bool CanExplode(int i, int j) => !ScriptureWorldSystem.CitiesUnbreakable;
    }
    public class CityStone : SkyTile { protected override Color MapColor => new(110, 124, 154); protected override bool BlocksLight => false; }
    public class CityBrick : SkyTile { protected override Color MapColor => new(206, 218, 234); }
    public class CityRoof : SkyTile { protected override Color MapColor => new(62, 138, 164); protected override bool BlocksLight => false; }

    // ---------------------------------------------------------------- shared underside of every island
    public class MistCloud : SkyTile { protected override Color MapColor => new(190, 204, 228); protected override bool BlocksLight => false; }
}
