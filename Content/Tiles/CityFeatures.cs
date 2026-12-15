using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Players;
using ScriptureMod.Common.Systems;
using ScriptureMod.Content.Buffs;

namespace ScriptureMod.Content.Tiles
{
    /// <summary>
    /// The golden fountain in Zion's cathedral. Right-click: a free Nurse (full life and mana, every debuff
    /// removed) plus ten minutes of Sanctified.
    /// </summary>
    public class AmbrosiaFountain : SacredFurniture
    {
        public override int Width => 5;
        public override int Height => 4;
        protected override Color MapColor => new(255, 210, 90);
        protected override Vector3 Glow => new(1.0f, 0.82f, 0.38f);

        private static uint nextUse;

        public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ItemID.GreaterHealingPotion;
        }

        public override bool RightClick(int i, int j)
        {
            if (Main.GameUpdateCount < nextUse) return true;
            nextUse = Main.GameUpdateCount + 20;

            Player player = Main.LocalPlayer;
            bool fresh = !player.HasBuff<Sanctified>();

            // every debuff goes, like the Nurse (but she keeps Potion Sickness: the fountain does not)
            bool cleansed = false;
            for (int b = Player.MaxBuffs - 1; b >= 0; b--)
            {
                int type = player.buffType[b];
                if (type > 0 && Main.debuff[type])
                {
                    player.DelBuff(b);
                    cleansed = true;
                }
            }

            player.AddBuff(ModContent.BuffType<Sanctified>(), Sanctified.Duration);

            // the buff raises the maximums on the next tick, so fill to the new maximum now
            int life = player.statLifeMax2 + (fresh ? Sanctified.BonusLife : 0);
            int mana = player.statManaMax2 + (fresh ? Sanctified.BonusMana : 0);
            if (player.statLife < life) player.HealEffect(life - player.statLife);
            if (player.statMana < mana) player.ManaEffect(mana - player.statMana);
            player.statLife = life;
            player.statMana = mana;

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4, player.Center);
            for (int d = 0; d < 24; d++)
            {
                Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.GoldFlame, 0f, -2f, 0, default, 1.4f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(3f, 3f) + new Vector2(0f, -1.5f);
            }
            Main.NewText(cleansed ? "The ambrosia heals you, washes your ailments away and sanctifies you."
                                  : "The ambrosia heals you and sanctifies you.", 255, 224, 130);

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, player.whoAmI);
                NetMessage.SendData(MessageID.PlayerBuffs, -1, -1, null, player.whoAmI);
            }
            return true;
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            // golden motes rise from the top of the jet
            Tile t = Main.tile[i, j];
            if (t.TileFrameX == 2 * 18 && t.TileFrameY == 0 && Main.rand.NextBool(8))
            {
                Dust d = Dust.NewDustPerfect(new Vector2(i * 16 + 8, j * 16 + 4), DustID.GoldFlame,
                    new Vector2(Main.rand.NextFloat(-0.7f, 0.7f), Main.rand.NextFloat(-1.8f, -0.8f)), 0, default, 1f);
                d.noGravity = true;
            }
        }
    }

    /// <summary>
    /// A Heavenly waystone at a city's gate. It is dormant until you have spoken to that city's Warden; then
    /// right-click it to travel to any waystone you have awakened.
    /// </summary>
    public class CelestialWaystone : SacredFurniture
    {
        public override int Width => 3;
        public override int Height => 4;
        protected override Color MapColor => new(140, 210, 255);
        protected override Vector3 Glow => new(0.45f, 0.7f, 1.0f);

        public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ItemID.RecallPotion;
        }

        public override bool RightClick(int i, int j)
        {
            int city = WaystoneSystem.CityAt(new Vector2(i * 16f, j * 16f));
            if (city < 0) return true;

            var waystones = Main.LocalPlayer.GetModPlayer<WaystonePlayer>();
            if (!waystones.IsUnlocked(city))
            {
                Main.NewText($"The waystone of {CityNames.Get(city)} is dormant. Speak to its Warden to awaken it.", 255, 230, 140);
                return true;
            }

            WaystoneUISystem.Open(new Vector2(i * 16f + 8f, j * 16f + 8f));
            return true;
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            Tile t = Main.tile[i, j];
            if (t.TileFrameX == 18 && t.TileFrameY == 0 && Main.rand.NextBool(10))
            {
                Dust d = Dust.NewDustPerfect(new Vector2(i * 16 + 8, j * 16 + 8), DustID.BlueTorch,
                    new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(-1.2f, -0.4f)), 0, default, 1f);
                d.noGravity = true;
            }
        }
    }
}
