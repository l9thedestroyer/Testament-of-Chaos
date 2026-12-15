using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Common.Systems
{
    /// <summary>
    /// The waystone travel effect. A beam of light comes down on the traveller, lifts them up, they vanish, and at the
    /// other island a beam comes down and lowers them to the ground. The beams are world events that every client
    /// draws (the one who travels announces them, the server passes them on), so everyone nearby sees them.
    /// Tuning: the timings and sizes below.
    /// </summary>
    public static class TeleportBeams
    {
        public const int Departure = 0, Arrival = 1;

        /// <summary>How tall a beam is, in pixels (it reaches up out of sight).</summary>
        public const float Height = 1700f;

        // departure: the beam comes down (Charge), the traveller is lifted (Rise), then they teleport
        public const int DepartCharge = 18, DepartRise = 52;
        public const int DepartTeleport = DepartCharge + DepartRise, DepartLife = DepartTeleport + 30;

        // arrival: the beam comes down (Head), the traveller is lowered (Fall) and lands; the beam lingers, then fades
        public const int ArriveHead = 8, ArriveFall = 36;
        public const int ArriveLand = ArriveHead + ArriveFall, ArriveLife = ArriveLand + 40;

        /// <summary>How many pixels above the ground the traveller appears and falls from.</summary>
        public const float ArriveDrop = 48f;

        public sealed class Beam
        {
            public int Kind;
            public Vector2 Base;        // where the beam meets the ground (world pixels)
            public int Age;
        }

        public static readonly List<Beam> Active = new();

        public static int Life(int kind) => kind == Departure ? DepartLife : ArriveLife;

        /// <summary>Shows a beam here and, in multiplayer, tells everyone else to show it too.</summary>
        public static void Announce(int kind, Vector2 ground)
        {
            Spawn(kind, ground);
            if (Main.netMode != NetmodeID.MultiplayerClient) return;

            ModPacket packet = ModContent.GetInstance<global::ScriptureMod.ScriptureMod>().GetPacket();
            packet.Write((byte)PacketType.Beam);
            packet.Write((byte)kind);
            packet.Write(ground.X);
            packet.Write(ground.Y);
            packet.Send();
        }

        /// <summary>Adds a beam to this client's list (nothing happens on a dedicated server).</summary>
        public static void Spawn(int kind, Vector2 ground)
        {
            if (Main.dedServ) return;
            Active.Add(new Beam { Kind = kind, Base = ground, Age = 0 });
            while (Active.Count > 24) Active.RemoveAt(0);

            SoundEngine.PlaySound(SoundID.Item29 with { Pitch = kind == Departure ? 0.3f : -0.2f }, ground);
        }

        /// <summary>0 to 1: how bright the beam is right now (rises quickly, holds, then fades).</summary>
        public static float Intensity(Beam b)
        {
            float ramp = Math.Min(1f, (b.Age + 1) / 4f);
            int hold = b.Kind == Departure ? DepartTeleport : ArriveLand + 12;
            int life = Life(b.Kind);
            float fade = b.Age <= hold ? 1f : Math.Max(0f, 1f - (b.Age - hold) / (float)(life - hold));
            return ramp * fade;
        }

        /// <summary>0 to 1: how far down the beam has come (it grows from the sky to the ground).</summary>
        public static float HeadProgress(Beam b)
        {
            int head = b.Kind == Departure ? DepartCharge : ArriveHead;
            float t = Math.Min(1f, b.Age / (float)head);
            return 1f - (1f - t) * (1f - t);
        }
    }

    /// <summary>Ages, lights and sparkles the beams, and draws them.</summary>
    public class TeleportBeamSystem : ModSystem
    {
        public override void ClearWorld() => TeleportBeams.Active.Clear();

        public override void PostUpdateEverything()
        {
            if (Main.dedServ) return;
            var list = TeleportBeams.Active;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.Age++;
                if (b.Age >= TeleportBeams.Life(b.Kind))
                {
                    list.RemoveAt(i);
                    continue;
                }

                float k = TeleportBeams.Intensity(b);
                bool reached = b.Age >= (b.Kind == TeleportBeams.Departure ? TeleportBeams.DepartCharge : TeleportBeams.ArriveHead);

                // light along the foot of the beam
                if (reached)
                    for (float h = 0f; h <= 480f; h += 48f)
                        Lighting.AddLight(b.Base + new Vector2(0f, -h), 1.0f * k, 0.88f * k, 0.55f * k);

                // motes: rising on the way up, falling on the way down
                if (reached && k > 0.15f)
                {
                    float dirY = b.Kind == TeleportBeams.Departure ? -1f : 1f;
                    for (int n = 0; n < 2; n++)
                    {
                        Vector2 pos = b.Base + new Vector2(Main.rand.NextFloat(-30f, 30f), -Main.rand.NextFloat(0f, 900f));
                        Dust d = Dust.NewDustPerfect(pos, Main.rand.NextBool(3) ? DustID.BlueTorch : DustID.GoldFlame,
                            new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), dirY * Main.rand.NextFloat(3f, 7f)),
                            0, default, Main.rand.NextFloat(0.9f, 1.5f));
                        d.noGravity = true;
                    }
                }

                // bursts of light at the key moments
                if (b.Kind == TeleportBeams.Departure)
                {
                    if (b.Age == TeleportBeams.DepartCharge) Burst(b.Base, 26);
                    if (b.Age == TeleportBeams.DepartTeleport) Burst(b.Base + new Vector2(0f, -60f), 44);
                }
                else
                {
                    if (b.Age == TeleportBeams.ArriveHead) Burst(b.Base, 30);
                    if (b.Age == TeleportBeams.ArriveLand) Burst(b.Base, 22);
                }
            }
        }

        private static void Burst(Vector2 centre, int count)
        {
            for (int n = 0; n < count; n++)
            {
                Dust d = Dust.NewDustPerfect(centre, Main.rand.NextBool(3) ? DustID.BlueTorch : DustID.GoldFlame,
                    Main.rand.NextVector2Circular(5f, 5f) + new Vector2(0f, -1.5f), 0, default, Main.rand.NextFloat(1f, 1.7f));
                d.noGravity = true;
            }
        }

        // ------------------------------------------------------------------ drawing

        // outer glow to white-hot core
        private static readonly float[] Widths = { 1f, 0.62f, 0.34f, 0.14f };
        private static readonly float[] Strength = { 0.10f, 0.17f, 0.30f, 0.60f };
        private static readonly Color[] Tint =
        {
            new Color(255, 205, 100), new Color(255, 225, 150), new Color(255, 245, 205), new Color(255, 255, 255)
        };

        public override void PostDrawTiles()
        {
            if (Main.gameMenu || TeleportBeams.Active.Count == 0) return;

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            foreach (var b in TeleportBeams.Active)
                DrawBeam(b);
            Main.spriteBatch.End();
        }

        private static void DrawBeam(TeleportBeams.Beam b)
        {
            float k = TeleportBeams.Intensity(b);
            if (k <= 0.01f) return;

            float flash = b.Kind == TeleportBeams.Arrival ? 1f + 0.7f * Math.Max(0f, 1f - b.Age / 10f) : 1f;
            float pulse = 1f + 0.07f * (float)Math.Sin(b.Age * 0.5f);
            float width = 66f * flash * pulse * (0.55f + 0.45f * k);        // narrows as it fades

            float bottom = b.Base.Y;
            float top = bottom - TeleportBeams.Height;
            float head = top + (bottom - top) * TeleportBeams.HeadProgress(b);     // the beam reaches down to here

            float y0 = (float)Math.Floor(Math.Max(top, Main.screenPosition.Y - 16f) / 8f) * 8f;
            float y1 = Math.Min(head, Main.screenPosition.Y + Main.screenHeight + 16f);

            for (float y = y0; y < y1; y += 8f)
            {
                float f = Math.Clamp((y - top) / TeleportBeams.Height, 0f, 1f);
                float glow = 0.25f + 0.75f * (float)Math.Pow(f, 1.5);                       // brighter toward the ground
                float tip = head < bottom ? 0.6f * Math.Max(0f, 1f - (head - y) / 120f) : 0f;  // bright leading edge
                float a = Math.Min(1.2f, glow + tip) * k;

                for (int l = 0; l < Widths.Length; l++)
                {
                    int w = (int)(width * Widths[l]);
                    if (w < 2) continue;
                    Box((int)(b.Base.X - w / 2f), (int)y, w, 8, Tint[l] * (Strength[l] * a));
                }
            }

            // a pool of light where it lands, and a ring that spreads when it first touches down
            int reachedAt = b.Kind == TeleportBeams.Departure ? TeleportBeams.DepartCharge : TeleportBeams.ArriveHead;
            if (b.Age < reachedAt) return;

            for (int i = 0; i < 5; i++)
            {
                int w = (int)((150 - i * 24) * (0.7f + 0.3f * k));
                Box((int)(b.Base.X - w / 2f), (int)b.Base.Y - 3 - i * 2, w, 3, Tint[1] * (0.10f * k));
            }
            int since = b.Age - reachedAt;
            if (since < 24)
            {
                float rk = 1f - since / 24f;
                int w = 40 + since * 9;
                Box((int)(b.Base.X - w / 2f), (int)b.Base.Y - 4, w, 3, Tint[3] * (0.55f * rk));
            }
        }

        private static void Box(int x, int y, int w, int h, Color color) =>
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle(x - (int)Main.screenPosition.X, y - (int)Main.screenPosition.Y, w, h),
                new Rectangle(0, 0, 1, 1), color);
    }

    /// <summary>
    /// The traveller's side of it: frozen while they are lifted and lowered (no moving, no items, no damage), so
    /// nothing can fight the movement. Only ever active on the player who is travelling.
    /// </summary>
    public class BeamPlayer : ModPlayer
    {
        private enum Phase { None, Rising, Falling }

        private Phase phase;
        private int timer, city;
        private float lift, lastY;
        private Vector2 start, dest, arrive;

        public bool Busy => phase != Phase.None;

        /// <summary>Starts the trip: the beam comes down, the player is lifted, then appears above 'target' and is lowered.</summary>
        public void Begin(int targetCity, Vector2 target)
        {
            if (phase != Phase.None) return;

            if (Player.mount.Active) Player.mount.Dismount(Player);
            Player.RemoveAllGrapplingHooks();

            city = targetCity;
            dest = target;
            start = Player.position;

            // lift as high as there is room for, up to 4 tiles (a low ceiling must not stop the trip)
            lift = 0f;
            for (float step = 64f; step > 0f; step -= 16f)
                if (!Collision.SolidCollision(Player.position - new Vector2(0f, step), Player.width, Player.height))
                {
                    lift = step;
                    break;
                }

            phase = Phase.Rising;
            timer = 0;
            lastY = start.Y;
            TeleportBeams.Announce(TeleportBeams.Departure, new Vector2(Player.Center.X, Player.Bottom.Y));
        }

        public override void SetControls()
        {
            if (phase == Phase.None) return;
            Player.controlLeft = Player.controlRight = Player.controlUp = Player.controlDown = false;
            Player.controlJump = Player.controlUseItem = Player.controlUseTile = false;
            Player.controlHook = Player.controlMount = Player.controlThrow = false;
        }

        public override bool CanUseItem(Item item) => phase == Phase.None;

        public override void PreUpdateMovement()
        {
            if (phase != Phase.None) Player.velocity = Vector2.Zero;        // nothing pushes or drops the player
        }

        public override void PostUpdate()
        {
            if (phase == Phase.None) return;
            if (Player.dead || Player.whoAmI != Main.myPlayer)
            {
                phase = Phase.None;
                return;
            }

            Player.immune = true;
            Player.immuneTime = 2;
            Player.immuneNoBlink = true;
            Player.fallStart = (int)(Player.position.Y / 16f);
            SyncPlayer();       // others see every step of it
            timer++;

            if (phase == Phase.Rising)
            {
                float t = MathHelper.Clamp((timer - TeleportBeams.DepartCharge) / (float)TeleportBeams.DepartRise, 0f, 1f);
                float y = start.Y - lift * t * t;                       // slow at first, then faster
                Player.position = new Vector2(start.X, y);
                Player.velocity = new Vector2(0f, y - lastY);
                lastY = y;

                if (timer >= TeleportBeams.DepartTeleport) Vanish();
            }
            else
            {
                float t = MathHelper.Clamp((timer - TeleportBeams.ArriveHead) / (float)TeleportBeams.ArriveFall, 0f, 1f);
                float y = MathHelper.Lerp(arrive.Y, dest.Y, t * t);     // falls faster and faster
                Player.position = new Vector2(dest.X, y);
                Player.velocity = new Vector2(0f, y - lastY);
                lastY = y;

                if (t >= 1f) Land();
            }
        }

        /// <summary>Sends the player's position and velocity to everyone, now (multiplayer only).</summary>
        private void SyncPlayer()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, Player.whoAmI);
        }

        /// <summary>The top of the lift: the player goes, and the arrival beam opens above the other waystone.</summary>
        private void Vanish()
        {
            arrive = dest - new Vector2(0f, TeleportBeams.ArriveDrop);

            Player.Teleport(arrive, TeleportationStyleID.RodOfDiscord);
            Player.velocity = Vector2.Zero;
            Player.fallStart = (int)(arrive.Y / 16f);
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, Player.whoAmI, arrive.X, arrive.Y, 1);

            phase = Phase.Falling;
            timer = 0;
            lastY = arrive.Y;
            TeleportBeams.Announce(TeleportBeams.Arrival, new Vector2(dest.X + Player.width / 2f, dest.Y + Player.height));
        }

        private void Land()
        {
            phase = Phase.None;
            Player.position = dest;
            Player.velocity = Vector2.Zero;
            Player.fallStart = (int)(dest.Y / 16f);
            SyncPlayer();

            Main.NewText($"The clouds carry you to {CityNames.Get(city)}.", 160, 215, 255);
        }
    }
}
