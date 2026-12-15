using Terraria.ModLoader;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Makes everything inside a sky city unbreakable (blocks, furniture, walls), so nothing there
    /// can be harvested. Toggle with ScriptureWorldSystem.CitiesUnbreakable.
    /// </summary>
    public class CityProtectionTile : GlobalTile
    {
        public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged) =>
            !ScriptureWorldSystem.InProtectedArea(i, j);

        public override bool CanExplode(int i, int j, int type) =>
            !ScriptureWorldSystem.InProtectedArea(i, j);
    }

    public class CityProtectionWall : GlobalWall
    {
        public override void KillWall(int i, int j, int type, ref bool fail)
        {
            if (ScriptureWorldSystem.InProtectedArea(i, j))
                fail = true;
        }

        public override bool CanExplode(int i, int j, int type) =>
            !ScriptureWorldSystem.InProtectedArea(i, j);
    }
}
