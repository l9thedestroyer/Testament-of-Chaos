using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Items.Gear
{
    /// <summary>Shared setup for everything made from an ore. Concrete items only say which ore (OreIndex).</summary>
    public abstract class OreGearItem : ModItem, IOreGear
    {
        public abstract int OreIndex { get; }
        protected OreData.Info Ore => OreData.All[OreIndex];
        /// <summary>Index into the tier tables (tier - 1).</summary>
        protected int T => Ore.Tier - 1;

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

        protected void Look(int width, int height, int valueMultiplier)
        {
            Item.width = width;
            Item.height = height;
            Item.rare = OreData.Rarity[T];
            Item.value = Item.sellPrice(silver: OreData.Value[T] * valueMultiplier / 4);
        }

        protected void MakeRecipe(int ore) =>
            CreateRecipe().AddIngredient(OreData.OreItemType(OreIndex), ore).AddTile(TileID.Anvils).Register();

        protected void Tip(List<TooltipLine> tooltips, string text) =>
            tooltips.Add(new TooltipLine(Mod, "OreEffect", text));
    }

    // ------------------------------------------------------------------ tools
    public abstract class OrePickaxe : OreGearItem, IOrePickaxe
    {
        public override void SetDefaults()
        {
            Look(40, 40, 8);
            Item.damage = OreData.PickDamage[T];
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 3f;
            Item.useTime = OreData.PickTime[T];
            Item.useAnimation = Item.useTime + 5;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.useTurn = true;
            Item.attackSpeedOnlyAffectsWeaponAnimation = true;
            Item.pick = OreData.PickPower[T];
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            if (Ore.Tier < 5)
                Tip(tooltips, "Can break tier " + (Ore.Tier + 1) + " ores: " + OreData.All[Ore.Tier].Name + " and " +
                    OreData.All[Ore.Tier + 5].Name);
        }

        public override void AddRecipes() => MakeRecipe(12);
    }

    public abstract class OreAxe : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(40, 40, 6);
            Item.damage = OreData.AxeDamage[T];
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 5f;
            Item.useTime = OreData.AxeTime[T];
            Item.useAnimation = Item.useTime + 6;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.useTurn = true;
            Item.axe = OreData.AxePower[T];
        }

        public override void AddRecipes() => MakeRecipe(10);
    }

    public abstract class OreHammer : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(40, 40, 6);
            Item.damage = OreData.HammerDamage[T];
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 6.5f;
            Item.useTime = OreData.HammerTime[T];
            Item.useAnimation = Item.useTime + 8;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.useTurn = true;
            Item.hammer = OreData.HammerPower[T];
        }

        public override void AddRecipes() => MakeRecipe(10);
    }

    // ------------------------------------------------------------------ weapons
    public abstract class OreSword : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(40, 40, 10);
            Item.damage = OreData.SwordDamage[T];
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 5f;
            Item.useTime = OreData.SwordTime[T];
            Item.useAnimation = Item.useTime;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
        }

        public override void MeleeEffects(Player player, Rectangle hitbox)
        {
            if (!Main.rand.NextBool(3)) return;
            Dust d = Dust.NewDustDirect(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height,
                DustID.TintableDustLighted, 0f, 0f, 0, Ore.Color, 1.1f);
            d.noGravity = true;
            d.velocity *= 0.3f;
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(Ore.Buff, Ore.BuffTicks);
            if (Ore.Heal > 0 && player.whoAmI == Main.myPlayer && player.statLife < player.statLifeMax2)
                player.Heal(Ore.Heal);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) => Tip(tooltips, Ore.Effect);
        public override void AddRecipes() => MakeRecipe(18);
    }

    public abstract class OreBow : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(40, 40, 9);
            Item.damage = OreData.BowDamage[T];
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 2f;
            Item.useTime = OreData.BowTime[T];
            Item.useAnimation = Item.useTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.UseSound = SoundID.Item5;
            Item.autoReuse = true;
            Item.shoot = ProjectileID.WoodenArrowFriendly;
            Item.shootSpeed = OreData.BowSpeed[T];
            Item.useAmmo = AmmoID.Arrow;
        }

        /// <summary>Heaven bows turn wooden arrows into piercing Jester's Arrows, Hell bows into Fire Arrows.</summary>
        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type,
            ref int damage, ref float knockback)
        {
            if (type == ProjectileID.WoodenArrowFriendly)
                type = Ore.Angelic ? ProjectileID.JestersArrow : ProjectileID.FireArrow;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) =>
            Tip(tooltips, Ore.Angelic ? "Wooden arrows become piercing Jester's Arrows" : "Wooden arrows become Fire Arrows");

        public override void AddRecipes() => MakeRecipe(16);
    }

    public abstract class OreStaff : OreGearItem
    {
        protected abstract int BoltType { get; }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            Item.staff[Type] = true;
        }

        public override void SetDefaults()
        {
            Look(40, 40, 9);
            Item.damage = OreData.StaffDamage[T];
            Item.DamageType = DamageClass.Magic;
            Item.mana = OreData.StaffMana[T];
            Item.knockBack = 3.5f;
            Item.useTime = OreData.StaffTime[T];
            Item.useAnimation = Item.useTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.UseSound = SoundID.Item43;
            Item.autoReuse = true;
            Item.shoot = BoltType;
            Item.shootSpeed = 10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) => Tip(tooltips, Ore.Effect);
        public override void AddRecipes() => MakeRecipe(16);
    }

    // ------------------------------------------------------------------ armor
    public abstract class OreHelmet : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(22, 20, 8);
            Item.defense = OreData.HelmetDefense[T];
        }

        public override bool IsArmorSet(Item head, Item body, Item legs) =>
            body.ModItem is OreBreastplate b && b.OreIndex == OreIndex &&
            legs.ModItem is OreLeggings l && l.OreIndex == OreIndex;

        public override void UpdateArmorSet(Player player) => OreData.ApplySet(player, OreIndex);
        public override void AddRecipes() => MakeRecipe(15);
    }

    public abstract class OreBreastplate : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(30, 20, 12);
            Item.defense = OreData.BodyDefense[T];
        }

        public override void AddRecipes() => MakeRecipe(25);
    }

    public abstract class OreLeggings : OreGearItem
    {
        public override void SetDefaults()
        {
            Look(22, 18, 10);
            Item.defense = OreData.LegsDefense[T];
        }

        public override void AddRecipes() => MakeRecipe(20);
    }
}
