using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Items.Gear;
using ScriptureMod.Content.Tiles.Ores;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// The ore progression: Crimtane's Deathbringer Pickaxe or Demonite's Nightmare Pickaxe is the only way into the first Heaven ore (Fulmenite) and the
    /// first Hell ore (Irite). Each ore's own pickaxe then opens the next tier of both. Only mining is gated, so a
    /// player who can already hold the right tool is never blocked, and nothing else in the game is touched.
    /// </summary>
    public class OreGateSystem : ModSystem
    {
        /// <summary>true: only the pickaxes above can break the ores. false: pick power alone decides (ore needs 65-85).</summary>
        public static bool Strict = true;
        /// <summary>true: the Corruption world's Nightmare Pickaxe (Demonite) opens tier 1 just like the Crimson world's Deathbringer Pickaxe (Crimtane).</summary>
        public static bool AllowNightmare = true;

        private static uint lastWarning;

        public override void Load() => Terraria.On_Player.PickTile += PickTileHook;
        public override void Unload() => Terraria.On_Player.PickTile -= PickTileHook;

        /// <summary>Tier of the pickaxe in hand: 0 = Crimtane, 1-5 = an ore's pickaxe, -1 = anything else.</summary>
        public static int HeldTier(Player player)
        {
            Item held = player.HeldItem;
            if (held.type == ItemID.DeathbringerPickaxe) return 0;
            if (AllowNightmare && held.type == ItemID.NightmarePickaxe) return 0;
            if (held.ModItem is IOrePickaxe pick) return OreData.All[pick.OreIndex].Tier;
            return -1;
        }

        private static void PickTileHook(Terraria.On_Player.orig_PickTile orig, Player self, int x, int y, int pickPower)
        {
            if (Strict)
            {
                Tile tile = Framing.GetTileSafely(x, y);
                if (tile.HasTile && TileLoader.GetTile(tile.TileType) is BreachOreTile ore && HeldTier(self) < ore.Tier - 1)
                {
                    if (self.whoAmI == Main.myPlayer && Main.GameUpdateCount - lastWarning > 90)
                    {
                        lastWarning = Main.GameUpdateCount;
                        CombatText.NewText(self.getRect(), new Color(255, 190, 90), "Needs " + OreData.Requirement(ore.Tier));
                    }
                    return;
                }
            }
            orig(self, x, y, pickPower);
        }
    }
}
