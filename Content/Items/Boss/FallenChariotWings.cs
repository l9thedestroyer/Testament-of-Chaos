using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Common.Players;

namespace ScriptureMod.Content.Items.Boss
{
    /// <summary>Ophanim's wings: very fast sideways, and they can hang in the air while flight time lasts.</summary>
    [AutoloadEquip(EquipType.Wings)]
    public class FallenChariotWings : ModItem
    {
        private const int FlyTime = 90;         // 60 = one second; hovering uses it up too
        private const float FlySpeed = 8.5f;
        private const float Acceleration = 2.2f;

        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Wing of the Fallen Chariot");

        public override LocalizedText Tooltip =>
            this.GetLocalization("Tooltip", () => "Hold DOWN and JUMP to hover briefly");

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
            ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(FlyTime, FlySpeed, Acceleration);
        }

        public override void SetDefaults()
        {
            Item.width = 34;
            Item.height = 30;
            Item.accessory = true;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) =>
            player.GetModPlayer<ChariotPlayer>().CanHover = true;

        public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling, ref float ascentWhenRising,
            ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
        {
            ascentWhenFalling = 0.75f;
            ascentWhenRising = 0.15f;
            maxCanAscendMultiplier = 1f;
            maxAscentMultiplier = 2f;
            constantAscend = 0.12f;
        }
    }
}
