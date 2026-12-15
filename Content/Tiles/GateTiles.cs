using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;
using ScriptureMod.Content.Items;

namespace ScriptureMod.Content.Tiles
{
    /// <summary>
    /// Unbreakable, unreplaceable block used for the Heaven and Hell barriers. Every part of a
    /// barrier is a gate: right-click it while carrying the right key.
    /// </summary>
    public abstract class BarrierTile : ModTile
    {
        protected abstract Color MapColor { get; }
        protected abstract bool Hell { get; }

        private int KeyType => Hell ? ModContent.ItemType<HellKey>() : ModContent.ItemType<HeavenKey>();
        private bool Unlocked => Hell ? GateSystem.HellOpen : GateSystem.HeavenOpen;

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = false;
            HitSound = SoundID.Tink;
            AddMapEntry(MapColor);
        }

        public override bool CanKillTile(int i, int j, ref bool blockDamaged) => false;
        public override bool CanExplode(int i, int j) => false;
        public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => false;
        public override bool Slope(int i, int j) => false;

        public override bool RightClick(int i, int j)
        {
            Player player = Main.LocalPlayer;
            if (!Unlocked && !player.HasItem(KeyType))
            {
                Main.NewText(Hell ? "The Gate of Hell is locked. You need the Hell Key."
                                  : "The Gate of Heaven is locked. You need the Heaven Key.", 255, 200, 90);
                return true;
            }
            // the passage opens where the gate is drawn: in line with the player
            GateSystem.RequestOpen(Hell, (int)(player.Center.X / 16f));
            return true;
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = KeyType;
        }
    }

    public class HeavenVeil : BarrierTile
    {
        protected override Color MapColor => new(255, 244, 190);
        protected override bool Hell => false;
    }

    public class HellSeal : BarrierTile
    {
        protected override Color MapColor => new(120, 24, 24);
        protected override bool Hell => true;
    }

    // Fixed centre gates from the previous version, kept so worlds that already have them still load.
    public class HeavenGateTile : BarrierTile
    {
        protected override Color MapColor => new(255, 205, 40);
        protected override bool Hell => false;
    }

    public class HellGateTile : BarrierTile
    {
        protected override Color MapColor => new(255, 90, 0);
        protected override bool Hell => true;
    }
}
