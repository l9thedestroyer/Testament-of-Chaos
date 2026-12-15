using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Items.Gear;
using ScriptureMod.Content.Tiles.Ores;

namespace ScriptureMod.Content.Items.Ores
{
    /// <summary>
    /// Items for the ten new pre-hardmode ores. Each one is crafted straight into that ore's tools, weapons and
    /// armor (Content/Items/Gear) at an anvil; there are no bars.
    /// </summary>
    public abstract class BreachOre : ModItem
    {
        protected abstract int OreTile { get; }
        protected abstract int OreIndex { get; }
        private OreData.Info Ore => OreData.All[OreIndex];

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(OreTile);
            Item.width = 24;
            Item.height = 24;
            Item.rare = OreData.Rarity[Ore.Tier - 1];
            Item.value = Item.sellPrice(silver: 4 + 2 * Ore.Tier);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "PreHardmodeOre", "Tier " + Ore.Tier + " ore of " + Ore.Theme));
            tooltips.Add(new TooltipLine(Mod, "OreNeeds", "Needs " + OreData.Requirement(Ore.Tier) + " to mine"));
        }
    }

    public class FulmeniteOre : BreachOre { protected override int OreTile => ModContent.TileType<FulmeniteOreTile>(); protected override int OreIndex => 0; }
    public class AquaviteOre : BreachOre { protected override int OreTile => ModContent.TileType<AquaviteOreTile>(); protected override int OreIndex => 1; }
    public class AgapiteOre : BreachOre { protected override int OreTile => ModContent.TileType<AgapiteOreTile>(); protected override int OreIndex => 2; }
    public class SophiteOre : BreachOre { protected override int OreTile => ModContent.TileType<SophiteOreTile>(); protected override int OreIndex => 3; }
    public class ElpiditeOre : BreachOre { protected override int OreTile => ModContent.TileType<ElpiditeOreTile>(); protected override int OreIndex => 4; }
    public class IriteOre : BreachOre { protected override int OreTile => ModContent.TileType<IriteOreTile>(); protected override int OreIndex => 5; }
    public class CindriteOre : BreachOre { protected override int OreTile => ModContent.TileType<CindriteOreTile>(); protected override int OreIndex => 6; }
    public class MaliciteOre : BreachOre { protected override int OreTile => ModContent.TileType<MaliciteOreTile>(); protected override int OreIndex => 7; }
    public class DeliriteOre : BreachOre { protected override int OreTile => ModContent.TileType<DeliriteOreTile>(); protected override int OreIndex => 8; }
    public class GloomiteOre : BreachOre { protected override int OreTile => ModContent.TileType<GloomiteOreTile>(); protected override int OreIndex => 9; }
}
