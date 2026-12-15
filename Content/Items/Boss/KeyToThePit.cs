using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Content.Projectiles.Bosses;

namespace ScriptureMod.Content.Items.Boss
{
    /// <summary>Greatsword on left click, flail on right click. Both loose shadow locusts.</summary>
    public class KeyToThePit : ModItem
    {
        public override LocalizedText DisplayName =>
            this.GetLocalization("DisplayName", () => "Key to the Bottomless Pit");

        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Swings loose shadow locusts\nRight click to hurl it on its chain");

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

        public override void SetDefaults()
        {
            Item.width = 64;
            Item.height = 64;
            Item.damage = 46;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 7f;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.UseSound = SoundID.Item71;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 5);
            Item.shoot = ModContent.ProjectileType<PitKeyFlail>();
            Item.shootSpeed = 16f;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            if (player.ownedProjectileCounts[ModContent.ProjectileType<PitKeyFlail>()] > 0)
                return false;       // wait for it to come back

            bool thrown = player.altFunctionUse == 2;
            Item.useStyle = thrown ? ItemUseStyleID.Shoot : ItemUseStyleID.Swing;
            Item.noMelee = thrown;
            Item.noUseGraphic = thrown;
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
            int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
                Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI);
            else
                for (int i = -1; i <= 1; i++)
                    Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.22f) * 0.6f,
                        ModContent.ProjectileType<PitLocust>(), damage / 2, knockback / 3f, player.whoAmI);
            return false;
        }
    }
}
