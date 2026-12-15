using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Walls
{
    /// <summary>Background arches behind the shrine and the altar. You walk in front of them.</summary>
    public abstract class SacredWall : ModWall
    {
        protected abstract Color MapColor { get; }
        protected virtual Vector3 Glow => Vector3.Zero;

        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = false;
            AddMapEntry(MapColor);
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            if (Glow == Vector3.Zero) return;
            r = Glow.X; g = Glow.Y; b = Glow.Z;
        }

        public override void KillWall(int i, int j, ref bool fail) => fail |= ScriptureWorldSystem.CitiesUnbreakable;
        public override bool CanExplode(int i, int j) => !ScriptureWorldSystem.CitiesUnbreakable;
    }

    public class ZionLampWall : SacredWall { protected override Color MapColor => new(232, 190, 70); }
    public class CityLampWall : SacredWall { protected override Color MapColor => new(62, 138, 164); }
    public class SanctumFrameWall : SacredWall { protected override Color MapColor => new(52, 32, 48); }
    public class SanctumEmberWall : SacredWall
    {
        protected override Color MapColor => new(255, 160, 40);
        protected override Vector3 Glow => new(0.9f, 0.5f, 0.15f);
    }
    public class AltarFrameWall : SacredWall { protected override Color MapColor => new(200, 160, 60); }
    public class AltarLightWall : SacredWall
    {
        protected override Color MapColor => new(255, 250, 225);
        protected override Vector3 Glow => new(1f, 0.95f, 0.8f);
    }
}
