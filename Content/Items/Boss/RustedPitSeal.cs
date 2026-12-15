using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Biomes;
using ScriptureMod.Content.Items.Materials;
using ScriptureMod.Content.Items.Ores;
using ScriptureMod.Content.NPCs.Bosses;

namespace ScriptureMod.Content.Items.Boss
{
    /// <summary>Calls Abaddon. Only works in the Hellbreach.</summary>
    public class RustedPitSeal : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 3;
            ItemID.Sets.SortingPriorityBossSpawns[Type] = 12;
        }

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.maxStack = 20;
            Item.rare = ItemRarityID.Orange;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.consumable = true;
        }

        public override bool CanUseItem(Player player) =>
            player.InModBiome<Hellbreach>() && !NPC.AnyNPCs(ModContent.NPCType<Abaddon>());

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Roar, player.position);
                int type = ModContent.NPCType<Abaddon>();
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.SpawnOnPlayer(player.whoAmI, type);
                else
                    NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
            }
            return true;
        }

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient(ModContent.ItemType<DustOfDespair>(), 15)
            .AddIngredient(ModContent.ItemType<IriteOre>(), 8)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
