using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Items.Materials;

namespace ScriptureMod.Content.Items
{
    /// <summary>Opens a gate. Not consumed. Forged at an altar from the Shattered Seal and a Chaos Soul.</summary>
    public abstract class GateKey : ModItem
    {
        protected abstract int Soul { get; }

        public override void SetDefaults()
        {
            Item.width = 16;
            Item.height = 30;
            Item.maxStack = 1;
            Item.rare = ItemRarityID.Yellow;
        }

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient(ModContent.ItemType<ShatteredSeal>())
            .AddIngredient(ModContent.ItemType<ChaosSoul>())
            .AddIngredient(Soul, 3)
            .AddTile(TileID.DemonAltar)         // Crimson Altars count too
            .Register();
    }

    public class HeavenKey : GateKey { protected override int Soul => ModContent.ItemType<AngelSoul>(); }
    public class HellKey : GateKey { protected override int Soul => ModContent.ItemType<DevilSoul>(); }
}
