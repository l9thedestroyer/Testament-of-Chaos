using Microsoft.Xna.Framework;
using Terraria.ID;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Tiles
{
    /// <summary>Blocks of the Hell city and the Devil's Sanctum. Unbreakable like the sky cities.</summary>
    public abstract class BrimTile : SkyTile
    {
        protected override int DustId => DustID.Torch;
        protected override bool BlocksLight => false;

        public override bool CanKillTile(int i, int j, ref bool blockDamaged) => !ScriptureWorldSystem.CitiesUnbreakable;
        public override bool CanExplode(int i, int j) => !ScriptureWorldSystem.CitiesUnbreakable;
    }

    public class BrimRock : BrimTile { protected override Color MapColor => new(58, 36, 40); }
    public class BrimBrick : BrimTile { protected override Color MapColor => new(128, 34, 30); }
    public class BrimRoof : BrimTile { protected override Color MapColor => new(30, 18, 24); }
    public class BrimEmber : BrimTile { protected override Color MapColor => new(255, 120, 30); }
}
