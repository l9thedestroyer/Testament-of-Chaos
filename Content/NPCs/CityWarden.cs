using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Common.Players;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.NPCs
{
    /// <summary>
    /// The Warden of a sky island: one per city, standing by the gate. Speaking to one awakens that city's
    /// Celestial Waystone for you. (It is a "town NPC" only so the chat window opens: it needs no house.)
    /// </summary>
    public class CityWarden : ModNPC
    {
        private static readonly string[] Greetings =
        {
            "The gates are quiet, traveller. Touch the waystone and the clouds will carry you where you like.",
            "I keep the gate. The cloud-roads keep themselves.",
            "Heaven is wide, and the stairs are all missing. Use the waystones.",
            "Mind the edge. Every island has one, and none of them has a rail.",
            "Your waystone here is awake. Rest easy; it will not forget you.",
            "Seen any of the other Wardens? We take it in turns to be bored."
        };

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
            NPCID.Sets.ActsLikeTownNPC[Type] = true;
            NPCID.Sets.NoTownNPCHappiness[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.townNPC = true;
            NPC.friendly = true;
            NPC.width = 24;
            NPC.height = 48;
            NPC.aiStyle = -1;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.lifeMax = 250;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0f;
            NPC.dontTakeDamage = true;
            NPC.dontTakeDamageFromHostiles = true;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.npcSlots = 0f;
            NPC.netAlways = true;
        }

        public override List<string> SetNPCNameList() => new()
        {
            "Raguel", "Zadkiel", "Jophiel", "Haniel", "Cassiel", "Barachiel", "Sandalphon", "Remiel", "Sariel", "Ithuriel"
        };

        public override bool CheckActive() => false;        // WaystoneSystem decides when it goes

        public override void AI()
        {
            NPC.velocity = Vector2.Zero;

            int city = WaystoneSystem.CityAt(NPC.Center);

            // keep to the post by the gate (a hit, a teleport or an older world could have moved it)
            if (Main.netMode != NetmodeID.MultiplayerClient && city >= 0)
            {
                Vector2 spot = WaystoneSystem.WardenSpot(city);
                if (Vector2.Distance(NPC.Bottom, spot) > 40f)
                {
                    NPC.Bottom = spot;
                    NPC.netUpdate = true;
                }
            }

            if (Main.netMode == NetmodeID.Server) return;

            // face whoever is near, else the street
            Player near = Main.LocalPlayer;
            if (!near.dead && Math.Abs(near.Center.X - NPC.Center.X) < 400f)
                NPC.direction = NPC.spriteDirection = near.Center.X > NPC.Center.X ? 1 : -1;

            Lighting.AddLight(NPC.Top, 0.5f, 0.45f, 0.25f);
        }

        // ------------------------------------------------------------------ talking

        public override bool CanChat() => true;

        public override string GetChat()
        {
            int city = WaystoneSystem.CityAt(NPC.Center);
            string name = CityNames.Get(city);

            // speaking to the Warden is what awakens the waystone
            bool fresh = Main.LocalPlayer.GetModPlayer<WaystonePlayer>().Unlock(city);
            if (fresh)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29, NPC.Center);
                return $"Welcome to {name}, traveller. I have awakened its waystone for you. " +
                       "From now on you can touch any awakened waystone and the clouds will carry you here.";
            }
            return Main.rand.Next(Greetings);
        }

        public override void SetChatButtons(ref string button, ref string button2)
        {
            button = "Waystones";
        }

        public override void OnChatButtonClicked(bool firstButton, ref string shopName)
        {
            if (!firstButton) return;
            Main.CloseNPCChatOrSign();
            WaystoneUISystem.Open(NPC.Center);
        }
    }
}
