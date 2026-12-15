using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ScriptureMod.Content.Items;
using ScriptureMod.Content.Tiles;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// Two locked barriers that span the whole world: Heaven's at the bottom of the Heaven band,
    /// Hell's at the top of the Hell band. They are not made of blocks: they are drawn over the
    /// world and enforced by position, so whatever stands behind them is left untouched.
    /// </summary>
    public class GateSystem : ModSystem
    {
        public const int Thickness = 4;
        private const int GateHalf = 4;          // the gate is 8 tiles wide

        public static bool HasGates, HeavenOpen, HellOpen;

        public static int HeavenGateY => WorldLayout.HeavenBottom;
        public static int HellGateY => WorldLayout.HellTop;

        public override void ClearWorld() => HasGates = HeavenOpen = HellOpen = clearPending = false;

        public override void SaveWorldData(TagCompound tag)
        {
            tag["hasGates"] = HasGates;
            tag["heavenOpen"] = HeavenOpen;
            tag["hellOpen"] = HellOpen;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            HasGates = tag.GetBool("hasGates");
            HeavenOpen = tag.GetBool("heavenOpen");
            HellOpen = tag.GetBool("hellOpen");
            clearPending = HellOpen || HeavenOpen;
        }

        public override void NetSend(BinaryWriter writer)
        {
            writer.Write(HasGates);
            writer.Write(HeavenOpen);
            writer.Write(HellOpen);
        }

        public override void NetReceive(BinaryReader reader)
        {
            HasGates = reader.ReadBoolean();
            HeavenOpen = reader.ReadBoolean();
            HellOpen = reader.ReadBoolean();
        }

        // ------------------------------------------------------------------ unlocking

        public static void RequestOpen(bool hell, int x)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = ModContent.GetInstance<global::ScriptureMod.ScriptureMod>().GetPacket();
                packet.Write((byte)PacketType.OpenGate);
                packet.Write(hell);
                packet.Write(x);
                packet.Send();
            }
            else
                Open(hell, x);
        }

        /// <summary>Runs in single player or on the server. Opens a passage centred on column x.</summary>
        public static void Open(bool hell, int x)
        {
            if (!HasGates) return;
            bool firstTime = !(hell ? HellOpen : HeavenOpen);
            if (hell) HellOpen = true; else HeavenOpen = true;

            ClearLine(hell);          // only old worlds have barrier blocks to remove

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.WorldData);

            if (!firstTime) return;
            string msg = hell ? "The Gate of Hell grinds open." : "The Gate of Heaven swings open.";
            if (Main.netMode == NetmodeID.Server)
                Terraria.Chat.ChatHelper.BroadcastChatMessage(
                    Terraria.Localization.NetworkText.FromLiteral(msg), new Color(255, 200, 90));
            else
                Main.NewText(msg, 255, 200, 90);
        }

        /// <summary>Removes every barrier block on one line (and any old pillars beside it).</summary>
        private static void ClearLine(bool hell)
        {
            int y0 = hell ? HellGateY - 12 : HeavenGateY, height = 12 + Thickness;
            for (int x = 0; x < Main.maxTilesX; x++)
                for (int y = y0; y < y0 + height; y++)
                    if (IsBarrier(x, y))
                    {
                        Tile t = Main.tile[x, y];
                        t.HasTile = false;
                    }

            if (Main.netMode == NetmodeID.Server)
                for (int x = 0; x < Main.maxTilesX; x += 200)
                    NetMessage.SendTileSquare(-1, x, y0, Math.Min(200, Main.maxTilesX - x), height);
        }

        private bool clearPending;

        /// <summary>Worlds with a gate opened in an earlier version lose the rest of that line too.</summary>
        public override void PostUpdateWorld()
        {
            if (!clearPending) return;
            clearPending = false;
            if (HellOpen) ClearLine(true);
            if (HeavenOpen) ClearLine(false);
        }

        private static bool IsBarrier(int x, int y)
        {
            Tile t = Main.tile[x, y];
            return t.HasTile && TileLoader.GetTile(t.TileType) is BarrierTile;
        }

        // ------------------------------------------------------------------ the gate that follows you

        public override void PostDrawTiles()
        {
            Player player = Main.LocalPlayer;
            if (!HasGates || Main.gameMenu) return;

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            if (!HeavenOpen) { DrawWall(false); DrawGate(player, false); }
            if (!HellOpen) { DrawWall(true); DrawGate(player, true); }
            Main.spriteBatch.End();
        }

        /// <summary>A see-through curtain of light along the whole line.</summary>
        private static void DrawWall(bool hell)
        {
            int top = (hell ? HellGateY : HeavenGateY) * 16, height = Thickness * 16;
            if (top + height < Main.screenPosition.Y || top > Main.screenPosition.Y + Main.screenHeight) return;

            Color body = hell ? new Color(150, 20, 10) : new Color(255, 215, 90);
            Color edge = hell ? new Color(255, 110, 20) : new Color(255, 245, 190);
            int left = (int)Main.screenPosition.X / 16 * 16 - 16, width = Main.screenWidth + 48;
            float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 2f);

            Box(left, top, width, height, body * (0.3f + 0.1f * pulse));
            Box(left, top, width, 4, edge * 0.9f);
            Box(left, top + height - 4, width, 4, edge * 0.9f);
            for (int x = left / 48 * 48; x < left + width; x += 48)
                Box(x, top + 4, 4, height - 8, edge * (0.35f + 0.25f * pulse));
        }

        /// <summary>The door with the lock, which follows the player along the wall.</summary>
        private static void DrawGate(Player player, bool hell)
        {
            int line = hell ? HellGateY : HeavenGateY;
            if (player.dead || Math.Abs(player.Center.Y / 16f - line) > 40) return;

            int x = Math.Clamp((int)(player.Center.X / 16f), 20, Main.maxTilesX - 20);
            int left = (x - GateHalf) * 16, top = line * 16;
            int width = GateHalf * 32, height = Thickness * 16;

            Color frame = hell ? new Color(90, 14, 8) : new Color(214, 170, 60);
            Color glow = hell ? new Color(255, 110, 20) : new Color(255, 240, 170);

            // pillars stand on the side you come from: above Hell's line, below Heaven's
            int pillarTop = hell ? top - 112 : top + height;
            Box(left - 16, pillarTop, 16, 112, frame * 0.7f);
            Box(left + width, pillarTop, 16, 112, frame * 0.7f);
            Box(left - 20, hell ? pillarTop - 8 : pillarTop + 112, 24, 8, glow);
            Box(left + width - 4, hell ? pillarTop - 8 : pillarTop + 112, 24, 8, glow);

            // closed doors with bars and a lock, see-through like the rest of the wall
            Box(left, top, width, height, frame * 0.5f);
            for (int bx = left + 10; bx < left + width; bx += 20)
                Box(bx, top + 4, 6, height - 8, glow * 0.7f);
            Box(left + width / 2 - 10, top + height / 2 - 8, 20, 18, glow);
            Box(left + width / 2 - 3, top + height / 2 - 2, 6, 8, Color.Black);
        }

        private static void Box(int x, int y, int w, int h, Color color) =>
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle(x - (int)Main.screenPosition.X, y - (int)Main.screenPosition.Y, w, h),
                new Rectangle(0, 0, 1, 1), color);

        // ------------------------------------------------------------------ generation

        public override void PostWorldGen()
        {
            if (WorldLayout.IsTall)
                HasGates = true;
        }

        internal static void RemoveChests(int x0, int y0, int x1, int y1)
        {
            for (int i = 0; i < Main.maxChests; i++)
            {
                Chest c = Main.chest[i];
                if (c != null && c.x >= x0 && c.x <= x1 && c.y >= y0 && c.y <= y1)
                    Main.chest[i] = null;
            }
        }
    }

    /// <summary>
    /// Enforces the locks by position, so it does not matter how the player got there
    /// (Rod of Discord, potions, mirrors, beds, pylons, other mods): past a locked gate = sent back.
    /// </summary>
    public class GatePlayer : ModPlayer
    {
        private Vector2? lastSafe;
        private int messageCooldown;
        private bool rightWasDown;

        /// <summary>Makes a locked wall act like a floor or ceiling.</summary>
        public override void PreUpdateMovement()
        {
            if (!GateSystem.HasGates || Player.dead) return;

            if (!GateSystem.HellOpen)
            {
                float floor = GateSystem.HellGateY * 16;
                if (Player.Bottom.Y <= floor + 8f && Player.Bottom.Y + Player.velocity.Y >= floor)
                {
                    Player.velocity.Y = floor - Player.Bottom.Y;
                    Player.fallStart = (int)(Player.position.Y / 16f);
                }
            }

            if (!GateSystem.HeavenOpen)
            {
                float roof = (GateSystem.HeavenGateY + GateSystem.Thickness) * 16;
                if (Player.Top.Y >= roof - 8f && Player.Top.Y + Player.velocity.Y < roof)
                {
                    Player.velocity.Y = Math.Max(roof - Player.Top.Y, 0.01f);
                    Player.jump = 0;
                }
            }
        }

        /// <summary>Right-clicking a locked wall with the right key opens it.</summary>
        private void UseWall()
        {
            bool clicked = Main.mouseRight && !rightWasDown;
            rightWasDown = Main.mouseRight;
            if (Player.mouseInterface || Vector2.Distance(Player.Center, Main.MouseWorld) > 160f) return;

            float y = Main.MouseWorld.Y / 16f;
            bool hell;
            if (!GateSystem.HellOpen && y >= GateSystem.HellGateY && y < GateSystem.HellGateY + GateSystem.Thickness)
                hell = true;
            else if (!GateSystem.HeavenOpen && y >= GateSystem.HeavenGateY && y < GateSystem.HeavenGateY + GateSystem.Thickness)
                hell = false;
            else
                return;

            // old worlds still have barrier blocks, which handle the click themselves
            Point at = Main.MouseWorld.ToTileCoordinates();
            Tile tile = Main.tile[at.X, at.Y];
            if (tile.HasTile && TileLoader.GetTile(tile.TileType) is BarrierTile) return;

            int key = hell ? ModContent.ItemType<HellKey>() : ModContent.ItemType<HeavenKey>();
            Player.noThrow = 2;
            Player.cursorItemIconEnabled = true;
            Player.cursorItemIconID = key;
            if (!clicked) return;

            if (Player.HasItem(key))
                GateSystem.RequestOpen(hell, (int)(Player.Center.X / 16f));
            else
                Main.NewText(hell ? "The Gate of Hell is locked. You need the Hell Key."
                                  : "The Gate of Heaven is locked. You need the Heaven Key.", 255, 200, 90);
        }

        public override void OnEnterWorld() => lastSafe = null;

        private static bool Allowed(Vector2 position, int height)
        {
            int y = (int)((position.Y + height / 2f) / 16f);
            if (!GateSystem.HeavenOpen && y < GateSystem.HeavenGateY + GateSystem.Thickness / 2) return false;
            if (!GateSystem.HellOpen && y >= GateSystem.HellGateY + GateSystem.Thickness / 2) return false;
            return true;
        }

        public override void PostUpdate()
        {
            if (messageCooldown > 0) messageCooldown--;
            if (!GateSystem.HasGates || Player.whoAmI != Main.myPlayer || Player.dead) return;

            UseWall();

            if (Allowed(Player.position, Player.height))
            {
                lastSafe = Player.position;
                return;
            }

            Vector2 back = lastSafe is Vector2 safe && Allowed(safe, Player.height)
                ? safe
                : new Vector2(Main.spawnTileX * 16 + 8 - Player.width / 2, Main.spawnTileY * 16 - Player.height);

            Player.RemoveAllGrapplingHooks();
            Player.Teleport(back, TeleportationStyleID.RodOfDiscord);
            Player.velocity = Vector2.Zero;
            Player.fallStart = (int)(back.Y / 16f);
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, Player.whoAmI, back.X, back.Y, 1);

            if (messageCooldown == 0)
            {
                Main.NewText("A locked gate bars your way.", 255, 200, 90);
                messageCooldown = 120;
            }
        }
    }
}
