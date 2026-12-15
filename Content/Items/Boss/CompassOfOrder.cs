using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Content.Buffs;
using ScriptureMod.Content.Projectiles.Bosses;

namespace ScriptureMod.Content.Items.Boss
{
    /// <summary>Summon weapon: each use adds an eye to the rings turning around you.</summary>
    public class CompassOfOrder : ModItem
    {
        public override LocalizedText DisplayName => this.GetLocalization("DisplayName", () => "The Compass of Order");

        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Summons rotating rings of eyes around you\nThe eyes strike what they touch and fire at nearby enemies");

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
            ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
            ItemID.Sets.LockOnIgnoresCollision[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 34;
            Item.height = 34;
            Item.damage = 17;
            Item.DamageType = DamageClass.Summon;
            Item.knockBack = 2f;
            Item.mana = 10;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.UseSound = SoundID.Item44;
            Item.noMelee = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 2);
            Item.buffType = ModContent.BuffType<OrderedEyesBuff>();
            Item.shoot = ModContent.ProjectileType<OrderedEye>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
            int type, int damage, float knockback)
        {
            player.AddBuff(Item.buffType, 2);
            var eye = Projectile.NewProjectileDirect(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
            eye.originalDamage = Item.damage;
            return false;
        }
    }
}
