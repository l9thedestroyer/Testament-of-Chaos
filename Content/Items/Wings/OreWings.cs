using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Items.Gear;
using ScriptureMod.Content.Items.Materials;

namespace ScriptureMod.Content.Items.Wings
{
    /// <summary>
    /// One pair of wings per ore. Heaven wings use Angel Dust and Angel Souls, Hell wings use Dust of
    /// Despair and Devil Souls. Each tier flies longer, faster and climbs harder than the one before.
    /// </summary>
    public abstract class OreWings : ModItem
    {
        protected abstract int OreIndex { get; }
        private OreData.Info Ore => OreData.All[OreIndex];
        private int T => Ore.Tier - 1;

        // ---- recipe
        private const int OreCost = 20;
        private const int DustCost = 50;
        private const int SoulCost = 5;

        // ---- tier tables (tier 1..5)
        private static readonly int[] FlyTime = { 35, 50, 65, 80, 100 };      // 60 = one second
        private static readonly float[] FlySpeed = { 4f, 4.5f, 5f, 5.5f, 6.25f };
        private static readonly float[] Acceleration = { 1f, 1.1f, 1.2f, 1.35f, 1.5f };
        private static readonly float[] MaxAscent = { 1.5f, 1.75f, 2f, 2.25f, 2.5f };
        private static readonly float[] Climb = { 0.1f, 0.11f, 0.12f, 0.128f, 0.135f };

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
            ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(FlyTime[T], FlySpeed[T], Acceleration[T]);
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = OreData.Rarity[T];
            Item.value = Item.sellPrice(gold: Ore.Tier);
        }

        public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling, ref float ascentWhenRising,
            ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
        {
            ascentWhenFalling = 0.75f;
            ascentWhenRising = 0.15f;
            maxCanAscendMultiplier = 1f;
            maxAscentMultiplier = MaxAscent[T];
            constantAscend = Climb[T];
        }

        public override void AddRecipes()
        {
            int dust = Ore.Angelic ? ModContent.ItemType<AngelDust>() : ModContent.ItemType<DustOfDespair>();
            int soul = Ore.Angelic ? ModContent.ItemType<AngelSoul>() : ModContent.ItemType<DevilSoul>();

            CreateRecipe()
                .AddIngredient(OreData.OreItemType(OreIndex), OreCost)
                .AddIngredient(dust, DustCost)
                .AddIngredient(soul, SoulCost)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }

    // ---- Heaven, tiers 1-5
    [AutoloadEquip(EquipType.Wings)] public class FulmeniteWings : OreWings { protected override int OreIndex => 0; }
    [AutoloadEquip(EquipType.Wings)] public class AquaviteWings : OreWings { protected override int OreIndex => 1; }
    [AutoloadEquip(EquipType.Wings)] public class AgapiteWings : OreWings { protected override int OreIndex => 2; }
    [AutoloadEquip(EquipType.Wings)] public class SophiteWings : OreWings { protected override int OreIndex => 3; }
    [AutoloadEquip(EquipType.Wings)] public class ElpiditeWings : OreWings { protected override int OreIndex => 4; }

    // ---- Hell, tiers 1-5
    [AutoloadEquip(EquipType.Wings)] public class IriteWings : OreWings { protected override int OreIndex => 5; }
    [AutoloadEquip(EquipType.Wings)] public class CindriteWings : OreWings { protected override int OreIndex => 6; }
    [AutoloadEquip(EquipType.Wings)] public class MaliciteWings : OreWings { protected override int OreIndex => 7; }
    [AutoloadEquip(EquipType.Wings)] public class DeliriteWings : OreWings { protected override int OreIndex => 8; }
    [AutoloadEquip(EquipType.Wings)] public class GloomiteWings : OreWings { protected override int OreIndex => 9; }
}
