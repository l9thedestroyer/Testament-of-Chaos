using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Items.Boss
{
    /// <summary>The closer the nearest enemy, the harder you hit and the tougher you are.</summary>
    public class ShacklesOfTheAbyss : ModItem
    {
        private const float Far = 400f, Near = 64f;     // no bonus at 25 tiles, full bonus at 4
        private const float MaxDamage = 0.20f;
        private const int MaxDefense = 10;

        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Shackles of the Abyss");

        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "The closer you are to an enemy, the stronger you grow\nUp to 20% increased melee damage and 10 defense");

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.accessory = true;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            float nearest = Far;
            foreach (NPC npc in Main.npc)
            {
                if (!npc.CanBeChasedBy()) continue;
                // measured to the edge of the enemy, so big ones count fairly
                Vector2 edge = Vector2.Clamp(player.Center, npc.TopLeft, npc.BottomRight);
                nearest = System.Math.Min(nearest, Vector2.Distance(player.Center, edge));
            }

            float closeness = MathHelper.Clamp((Far - nearest) / (Far - Near), 0f, 1f);
            player.GetDamage(DamageClass.Melee) += MaxDamage * closeness;
            player.statDefense += (int)System.Math.Round(MaxDefense * closeness);
        }
    }
}
