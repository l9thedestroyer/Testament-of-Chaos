using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Content.Items.Gear;

namespace ScriptureMod.Content.Tiles.Ores
{
    /// <summary>
    /// The ten new pre-hardmode ores. Index 0-4 are Heaven (Fallen City), 5-9 are Hell (Hellbreach); each step is
    /// harder to mine than the one before. See ORES.md and OreData.cs. Breaking them is gated by OreGate.
    /// </summary>
    public abstract class BreachOreTile : ModTile
    {
        protected abstract Color MapColor { get; }
        public abstract int OreIndex { get; }

        public int Tier => OreData.All[OreIndex].Tier;
        protected bool Angelic => OreIndex < 5;

        public override void SetStaticDefaults()
        {
            TileID.Sets.Ore[Type] = true;
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;
            Main.tileSpelunker[Type] = true;
            Main.tileShine2[Type] = true;
            Main.tileShine[Type] = 900;
            Main.tileOreFinderPriority[Type] = (short)(350 + 10 * Tier);

            // blend into the ground the ore is found in
            int ground = Angelic ? ModContent.TileType<Breach.FallenMarble>() : ModContent.TileType<Breach.ScorchedRock>();
            Main.tileMerge[Type][ground] = true;
            Main.tileMerge[ground][Type] = true;

            MinPick = OreData.OreNeeds[Tier - 1];
            MineResist = OreData.MineResist[Tier - 1];
            HitSound = SoundID.Tink;
            DustType = Angelic ? DustID.Silver : DustID.Torch;
            AddMapEntry(MapColor, Language.GetOrRegister($"Mods.{Mod.Name}.OreMapNames.{Name}",
                () => Name.Replace("OreTile", " Ore")));
        }

        /// <summary>Bombs would skip the pickaxe requirement.</summary>
        public override bool CanExplode(int i, int j) => false;
    }

    public class FulmeniteOreTile : BreachOreTile { protected override Color MapColor => new(255, 226, 58); public override int OreIndex => 0; }
    public class AquaviteOreTile : BreachOreTile { protected override Color MapColor => new(42, 154, 232); public override int OreIndex => 1; }
    public class AgapiteOreTile : BreachOreTile { protected override Color MapColor => new(240, 80, 154); public override int OreIndex => 2; }
    public class SophiteOreTile : BreachOreTile { protected override Color MapColor => new(138, 80, 224); public override int OreIndex => 3; }
    public class ElpiditeOreTile : BreachOreTile { protected override Color MapColor => new(52, 200, 112); public override int OreIndex => 4; }
    public class IriteOreTile : BreachOreTile { protected override Color MapColor => new(255, 42, 26); public override int OreIndex => 5; }
    public class CindriteOreTile : BreachOreTile { protected override Color MapColor => new(255, 138, 16); public override int OreIndex => 6; }
    public class MaliciteOreTile : BreachOreTile { protected override Color MapColor => new(154, 208, 32); public override int OreIndex => 7; }
    public class DeliriteOreTile : BreachOreTile { protected override Color MapColor => new(224, 32, 208); public override int OreIndex => 8; }
    public class GloomiteOreTile : BreachOreTile { protected override Color MapColor => new(74, 104, 200); public override int OreIndex => 9; }
}
