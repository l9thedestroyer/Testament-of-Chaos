using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;
using ScriptureMod.Common.Players;
using ScriptureMod.Content.NPCs;

namespace ScriptureMod.Common.Systems
{
    /// <summary>Names for the sky cities, the same every time: the capital is Zion, the rest come from a list.</summary>
    public static class CityNames
    {
        private static readonly string[] Pool =
        {
            "Eden's Reach", "Bethel", "Sinai Heights", "Carmel", "Mahanaim", "Peniel", "Goshen", "Tabor", "Hermon", "Shiloh",
            "Salem", "Ararat", "Moriah", "Lebanon", "Gilead", "Bethany", "Nebo", "Horeb", "Zoar", "Kedesh",
            "Hebron", "Beulah", "Ophir", "Havilah", "Jubilee", "Selah", "Elim", "Succoth", "Ramah", "Gihon",
            "Pisgah", "Sharon", "Tirzah", "Mizpah", "Bethesda", "Emmaus", "Cana", "Patmos", "Berea", "Ephrath"
        };

        public static string Get(int city)
        {
            var cities = ScriptureWorldSystem.Cities;
            if (city < 0 || city >= cities.Count) return "the sky";
            if (cities[city].Capital) return "Zion";

            int n = Math.Max(0, city - 1);
            string name = Pool[n % Pool.Length];
            int round = n / Pool.Length;
            return round == 0 ? name : name + " " + (round + 1);
        }

        /// <summary>For the travel list: the name and where it lies compared with Zion.</summary>
        public static string Describe(int city)
        {
            var cities = ScriptureWorldSystem.Cities;
            SkyCityInfo c = cities[city];
            if (c.Capital) return "Zion, the Capital";

            SkyCityInfo zion = cities.FirstOrDefault(x => x.Capital) ?? cities[0];
            int dx = c.X - zion.X;
            string way = dx < 0 ? "west" : "east";
            string height = c.Y < zion.Y - 60 ? ", higher" : c.Y > zion.Y + 60 ? ", lower" : "";
            return $"{Get(city)}  ({Math.Abs(dx)} tiles {way} of Zion{height})";
        }
    }

    /// <summary>Which waystones this character has awakened. Kept per world, so one character can use many worlds.</summary>
    public class WaystonePlayer : ModPlayer
    {
        private readonly Dictionary<string, HashSet<int>> awakened = new();

        private static string WorldKey => "w_" + Main.ActiveWorldFileData.UniqueId.ToString("N");

        private HashSet<int> Current
        {
            get
            {
                if (!awakened.TryGetValue(WorldKey, out HashSet<int> set))
                    awakened[WorldKey] = set = new HashSet<int>();
                return set;
            }
        }

        public bool IsUnlocked(int city) => Current.Contains(city);

        /// <summary>Awakens a city's waystone. True if it was dormant before.</summary>
        public bool Unlock(int city) => city >= 0 && Current.Add(city);

        public IEnumerable<int> UnlockedCities => Current.Where(c => c >= 0 && c < ScriptureWorldSystem.Cities.Count).OrderBy(c => c);

        public override void SaveData(TagCompound tag)
        {
            var keys = new List<string>();
            foreach (var pair in awakened)
            {
                if (pair.Value.Count == 0) continue;
                keys.Add(pair.Key);
                tag[pair.Key] = pair.Value.ToList();
            }
            tag["waystoneWorlds"] = keys;
        }

        public override void LoadData(TagCompound tag)
        {
            awakened.Clear();
            foreach (string key in tag.GetList<string>("waystoneWorlds"))
                awakened[key] = new HashSet<int>(tag.GetList<int>(key));
        }
    }

    /// <summary>
    /// City lookups, the Warden spawning (one per sky island), the one-off upgrade for worlds made before the
    /// fountain and waystones existed, and the teleport itself.
    /// </summary>
    public class WaystoneSystem : ModSystem
    {
        /// <summary>True once the fountain and waystones have been placed in this world.</summary>
        public static bool FeaturesPlaced;

        /// <summary>True once every city has its single waystone shrine (worlds from before 0.17 get it once on load).</summary>
        public static bool ShrinesPlaced;

        public override void ClearWorld() { FeaturesPlaced = false; ShrinesPlaced = false; }

        public override void SaveWorldData(TagCompound tag)
        {
            tag["waystonesPlaced"] = FeaturesPlaced;
            tag["shrinesPlaced"] = ShrinesPlaced;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            FeaturesPlaced = tag.GetBool("waystonesPlaced");
            ShrinesPlaced = tag.GetBool("shrinesPlaced");
        }

        /// <summary>
        /// Index of the sky city that contains this world position (pixels), or -1. Where two cities' areas overlap
        /// the one whose street level is closest wins, so a Warden always belongs to exactly one city.
        /// </summary>
        public static int CityAt(Vector2 position)
        {
            var cities = ScriptureWorldSystem.Cities;
            float x = position.X / 16f, y = position.Y / 16f;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < cities.Count; i++)
            {
                SkyCityInfo c = cities[i];
                if (Math.Abs(x - c.X) <= c.HalfW + 8 && y >= c.Y - 100 && y <= c.Y + c.Depth + 20)
                {
                    float score = Math.Abs(y - c.Y) * 1000f + Math.Abs(x - c.X);
                    if (score < bestScore) { bestScore = score; best = i; }
                }
            }
            return best;
        }

        /// <summary>Where the Warden of a city stands: the point its feet touch, in world pixels.</summary>
        public static Vector2 WardenSpot(int city)
        {
            SkyCityInfo c = ScriptureWorldSystem.Cities[city];
            return new Vector2((c.WardenX >= 0 ? c.WardenX : c.X) * 16f, c.Y * 16f);
        }

        // ------------------------------------------------------------------ upgrade of older worlds + wardens

        public override void PostUpdateWorld()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;      // the server builds; clients receive the tiles
            if (ShrinesPlaced || ScriptureWorldSystem.Cities.Count == 0) return;

            bool fountains = !FeaturesPlaced;       // worlds from 0.16 already have their fountains
            FeaturesPlaced = true;
            ShrinesPlaced = true;
            CityFeatures.PlaceAll(fountains);
        }

        public override void PostUpdateNPCs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % 60 != 0) return;
            var cities = ScriptureWorldSystem.Cities;
            if (cities.Count == 0 || !FeaturesPlaced || !ShrinesPlaced) return;       // older worlds: wait until the shrines are in

            int type = ModContent.NPCType<CityWarden>();
            var has = new bool[cities.Count];
            foreach (NPC npc in Main.npc)
            {
                if (!npc.active || npc.type != type) continue;
                int city = CityAt(npc.Center);
                if (city < 0 || has[city])
                {
                    npc.active = false;         // not in a city, or a second warden for the same island
                    if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
                    continue;
                }
                has[city] = true;
            }

            for (int i = 0; i < cities.Count; i++)
            {
                if (has[i] || !PlayerNear(cities[i])) continue;
                Vector2 spot = WardenSpot(i);
                int index = NPC.NewNPC(new EntitySource_SpawnNPC(), (int)spot.X, (int)spot.Y, type);
                if (index >= Main.maxNPCs) return;
                Main.npc[index].netUpdate = true;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, index);
            }
        }

        private static bool PlayerNear(SkyCityInfo c) =>
            Main.player.Any(p => p.active && !p.dead &&
                Math.Abs(p.Center.X - c.X * 16f) < c.HalfW * 16f + 1800f &&
                Math.Abs(p.Center.Y - c.Y * 16f) < 1800f);

        // ------------------------------------------------------------------ travelling

        /// <summary>Why you can't go to this city right now, or null if you can.</summary>
        public static string CannotGo(int city)
        {
            SkyCityInfo c = ScriptureWorldSystem.Cities[city];
            // same rule GatePlayer uses: past a locked Gate of Heaven is out of bounds
            if (GateSystem.HasGates && !GateSystem.HeavenOpen && c.Y < GateSystem.HeavenGateY + GateSystem.Thickness / 2)
                return "The Gate of Heaven bars the way.";
            return null;
        }

        /// <summary>Teleports the local player to a city's waystone, arriving at the gate on the side they came from.</summary>
        public static void TravelTo(int city)
        {
            Player player = Main.LocalPlayer;
            var cities = ScriptureWorldSystem.Cities;
            if (player.dead || city < 0 || city >= cities.Count) return;
            if (!player.GetModPlayer<WaystonePlayer>().IsUnlocked(city)) return;
            if (player.GetModPlayer<BeamPlayer>().Busy) return;         // already on the way

            string blocked = CannotGo(city);
            if (blocked != null)
            {
                Main.NewText(blocked, 255, 200, 90);
                return;
            }

            SkyCityInfo c = cities[city];
            // the one waystone stands in the shrine; arrive on the side you came from (the Warden is on the east side)
            bool fromWest = player.Center.X / 16f < c.X;
            int tileX;
            if (c.ShrineX >= 0) tileX = fromWest ? c.ShrineX - 3 : c.ShrineX + 5;
            else tileX = c.WardenX >= 0 ? c.WardenX : c.X;

            Vector2 target = new Vector2(tileX * 16f + 8f - player.width / 2f, c.Y * 16f - player.height);

            // the beam lifts the player, they teleport, and a beam lowers them at the other end (see TeleportBeam.cs)
            WaystoneUISystem.Close();
            player.GetModPlayer<BeamPlayer>().Begin(city, target);
        }
    }

    // ====================================================================== the travel menu

    /// <summary>Opens and closes the travel menu.</summary>
    public class WaystoneUISystem : ModSystem
    {
        private static UserInterface ui;
        private static WaystoneUIState state;

        public static bool IsOpen => ui?.CurrentState != null;

        public override void Load()
        {
            if (Main.dedServ) return;
            ui = new UserInterface();
            state = new WaystoneUIState();
            state.Activate();
        }

        public override void Unload()
        {
            ui = null;
            state = null;
        }

        /// <summary>Opens the menu. 'from' is where you stand; it closes again if you walk away.</summary>
        public static void Open(Vector2 from)
        {
            if (ui == null) return;
            Main.playerInventory = false;
            state.Anchor = from;
            state.Rebuild();
            ui.SetState(state);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Close()
        {
            if (ui?.CurrentState == null) return;
            ui.SetState(null);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (ui?.CurrentState != null) ui.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
            if (index == -1) return;
            layers.Insert(index, new LegacyGameInterfaceLayer("ScriptureMod: Waystones", () =>
            {
                if (ui?.CurrentState != null) ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
        }
    }

    public class WaystoneUIState : UIState
    {
        public Vector2 Anchor;

        private UIPanel panel;
        private WaystoneMap map;

        public override void OnInitialize()
        {
            panel = new UIPanel();
            panel.Width.Set(700f, 0f);
            panel.Height.Set(500f, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.45f;
            panel.BackgroundColor = new Color(18, 22, 52) * 0.97f;
            panel.BorderColor = new Color(255, 214, 110);
            Append(panel);

            var title = new UIText("Celestial Waystones", 0.8f, true);
            title.HAlign = 0.5f;
            title.Top.Set(4f, 0f);
            panel.Append(title);

            var close = new UITextPanel<string>("X", 0.8f);
            close.Width.Set(34f, 0f);
            close.Height.Set(34f, 0f);
            close.HAlign = 1f;
            close.Top.Set(-4f, 0f);
            close.OnLeftClick += (evt, el) => WaystoneUISystem.Close();
            panel.Append(close);

            map = new WaystoneMap();
            map.Left.Set(0f, 0f);
            map.Top.Set(48f, 0f);
            map.Width.Set(0f, 1f);
            map.Height.Set(-56f, 1f);
            panel.Append(map);
        }

        /// <summary>Called when the menu opens: remembers which city you are in.</summary>
        public void Rebuild() => map.Here = WaystoneSystem.CityAt(Anchor);

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (panel.ContainsPoint(Main.MouseScreen)) player.mouseInterface = true;

            // walking away, dying or opening the inventory closes it
            if (player.dead || Main.playerInventory || Vector2.Distance(player.Center, Anchor) > 520f)
                WaystoneUISystem.Close();
        }
    }
}
