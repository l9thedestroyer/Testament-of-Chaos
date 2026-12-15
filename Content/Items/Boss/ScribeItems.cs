using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ScriptureMod.Common.Systems;
using ScriptureMod.Content.Items.Materials;
using ScriptureMod.Content.NPCs.Bosses;
using ScriptureMod.Content.Projectiles;

namespace ScriptureMod.Content.Items.Boss
{
    /// <summary>A consumable that calls a boss.</summary>
    public abstract class Summoner : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 3;
            ItemID.Sets.SortingPriorityBossSpawns[Type] = 12;
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 20;
            Item.rare = ItemRarityID.LightRed;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.consumable = true;
        }

        protected static void Call(Player player, int type)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                NPC.SpawnOnPlayer(player.whoAmI, type);
            else
                NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
        }
    }

    /// <summary>Calls the Twin Scribes, only in the land between the Fallen City and the Hellbreach.</summary>
    public class BlankLedger : Summoner
    {
        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Summons the Twin Scribes\nUse on the surface between the Fallen City and the Hellbreach");

        public override bool CanUseItem(Player player) =>
            BiomeSites.Between(player) && !NPC.AnyNPCs(ModContent.NPCType<Metatron>()) &&
            !NPC.AnyNPCs(ModContent.NPCType<Samael>());

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Roar, player.position);
                Call(player, ModContent.NPCType<Metatron>());
                Call(player, ModContent.NPCType<Samael>());
            }
            return true;
        }

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient(ModContent.ItemType<AngelDust>(), 10)
            .AddIngredient(ModContent.ItemType<DustOfDespair>(), 10)
            .AddTile(TileID.Anvils)
            .Register();
    }

    /// <summary>Calls the Human Self, once the Twin Scribes are beaten.</summary>
    public class CrackedMirror : Summoner
    {
        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Summons the Human Self once the Twin Scribes have been defeated\n" +
                  "Defeating it kills you too, and leaves a Chaos Soul");

        public override bool CanUseItem(Player player) =>
            DownedBosses.Scribes && !NPC.AnyNPCs(ModContent.NPCType<HumanSelf>());

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Shatter, player.position);
                Call(player, ModContent.NPCType<HumanSelf>());
            }
            return true;
        }

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient(ItemID.Glass, 20)
            .AddIngredient(ModContent.ItemType<AngelDust>(), 5)
            .AddIngredient(ModContent.ItemType<DustOfDespair>(), 5)
            .AddTile(TileID.DemonAltar)
            .Register();
    }

    /// <summary>A tome that never writes the same thing twice.</summary>
    public class UnwrittenPage : ModItem
    {
        public override LocalizedText DisplayName => this.GetLocalization("DisplayName", () => "The Unwritten Page");

        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Writes something different every time");

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 32;
            Item.damage = 34;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 9;
            Item.knockBack = 3f;
            Item.useTime = 17;
            Item.useAnimation = 17;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item8;
            Item.shoot = ModContent.ProjectileType<ChaosInk>();
            Item.shootSpeed = 10f;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 3);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity,
            int type, int damage, float knockback)
        {
            for (int i = Main.rand.Next(1, 4); i > 0; i--)
                Projectile.NewProjectile(source, position,
                    velocity.RotatedByRandom(0.3f) * Main.rand.NextFloat(0.65f, 1.3f), type, damage, knockback,
                    player.whoAmI, Main.rand.Next(ChaosInk.Kinds));
            return false;
        }
    }

    /// <summary>A quill spear whose hits take turns between holy fire and hellfire.</summary>
    public class QuillOfDualities : ModItem
    {
        public override LocalizedText DisplayName => this.GetLocalization("DisplayName", () => "Quill of Dualities");

        public override LocalizedText Tooltip => this.GetLocalization("Tooltip",
            () => "Each hit alternates between holy fire and hellfire");

        public override void SetStaticDefaults() => ItemID.Sets.Spears[Type] = true;

        public override void SetDefaults()
        {
            Item.width = 44;
            Item.height = 44;
            Item.damage = 42;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 5f;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<QuillThrust>();
            Item.shootSpeed = 4f;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 3);
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] < 1;
    }
}
