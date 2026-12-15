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
    /// <summary>Calls Ophanim. Only works in the Fallen City.</summary>
    public class CrackedChariotWheel : ModItem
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
            player.InModBiome<FallenCity>() && !NPC.AnyNPCs(ModContent.NPCType<Ophanim>());

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Roar, player.position);
                int type = ModContent.NPCType<Ophanim>();
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.SpawnOnPlayer(player.whoAmI, type);
                else
                    NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
            }
            return true;
        }

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient(ModContent.ItemType<AngelDust>(), 15)
            .AddIngredient(ModContent.ItemType<FulmeniteOre>(), 8)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
