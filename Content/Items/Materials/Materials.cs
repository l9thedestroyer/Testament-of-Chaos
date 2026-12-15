using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Items.Materials
{
    /// <summary>Dusts and souls dropped by the Fallen City and Hellbreach enemies. Used to craft wings.</summary>
    public abstract class BreachMaterial : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 20;
            Item.height = 20;
            Item.maxStack = Item.CommonMaxStack;
        }
    }

    public abstract class BreachDust : BreachMaterial
    {
        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.Green;
            Item.value = Item.sellPrice(copper: 50);
        }
    }

    public abstract class BreachSoul : BreachMaterial
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 5;
            ItemID.Sets.ItemNoGravity[Type] = true;     // souls hang in the air
        }

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(silver: 20);
        }
    }

    /// <summary>One falls from the Twin Scribes. Half of what a gate key is made from.</summary>
    public class ShatteredSeal : BreachMaterial
    {
        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Once used to lock the realms away from mortal hands.");

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.Yellow;
        }
    }

    /// <summary>What is left after you defeat yourself.</summary>
    public class ChaosSoul : BreachSoul
    {
        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Combine with a Shattered Seal and three Angel or Devil Souls at an altar");
    }

    public class AngelDust : BreachDust { }
    public class AngelSoul : BreachSoul { }
    public class DevilSoul : BreachSoul { }

    public class DustOfDespair : BreachDust
    {
        public override LocalizedText DisplayName => this.GetLocalization("DisplayName", () => "Dust of Despair");
    }
}
