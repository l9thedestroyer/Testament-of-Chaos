# Scripture Beta
Raise `version` in build.txt with every new release and add it here.

## 0.18
- New: heavenly waystone travel. A bright golden beam comes down on you, you are lifted off the ground, and you vanish
  in a burst of light. At the other island a beam opens above the waystone and lowers you to the ground. Everyone
  nearby sees both beams (and you rising and falling) in multiplayer; the travelling player is frozen while it
  happens (no moving, no items, no damage), so it cannot glitch.
- Code: Common/Systems/TeleportBeam.cs. Timings and sizes are the constants at the top of TeleportBeams. Packets now
  start with a PacketType byte (ScriptureMod.cs).

## 0.17
- Waystones and Wardens fixed. Every sky city now has exactly ONE waystone and ONE Warden (before, a city could end up
  with a waystone at each gate, and a Warden could be counted for the wrong city where two city areas overlap).
- The waystone now stands in the middle of the island on a little shrine of its own: marble floor with a gold runner,
  two lit pillars (background, so you can walk through), a back wall, a roof with a spire. The Warden stands beside it.
  Nothing is placed inside a house any more. Zion's middle is its cathedral, so Zion's shrine stands in the open street
  just west of the west bell tower.
- New worlds: the middle of each town is left open while the streets are built (two streets grow outward from the plaza).
- Worlds from 0.16 or older are upgraded once when you load them: every old waystone is removed, the plaza is cleared
  (any building that sticks into it is taken down whole, chests included), and the shrine is built. The Warden walks to
  his new post by himself. Fountains are not touched.
- Fix: multiplayer clients no longer try to build the waystones/fountains themselves.
- Code: Common/Systems/CityFeatures.cs (placement), SkyCities.BuildShrine (the shrine), PlazaHalf and ShrineCenter in SkyCities.cs.

## 0.16
- Human Self, multiplayer: in a group, EVERYONE now dies as the black screen fades (Hardcore characters are left on
  1 life). Only whoever landed the killing blow still gets the Chaos Soul.
- New: Fountain of Ambrosia. Two golden fountains stand beside the altar in Zion's cathedral. Right-click: full life
  and mana, every debuff removed (Potion Sickness too), and the Sanctified buff for 10 minutes (+20% damage, +12% crit,
  +10% attack speed, +12 defense, +10% damage reduction, +60 life, +60 mana, faster regeneration, +20% move speed,
  +15% mining speed, +1 minion). Numbers at the top of Content/Buffs/Sanctified.cs.
- New: Celestial Waystones. Every sky city has a waystone just inside each gate, and one Warden (an angel with a
  halberd) who stands beside it. Speaking to the Warden awakens that city's waystone for you (it is saved per
  character and per world). Right-click any awakened waystone, or press "Waystones" while talking to a Warden, to open
  a map and travel to any waystone you have awakened. A waystone you haven't awakened is dormant.
- The travel menu is an interactive map: every city is drawn where it really is on a starry sky with drifting clouds,
  joined by constellation lines (gold between awakened cities). Awakened cities glow with a floating crystal; dormant
  ones are a grey "?". A pulsing marker shows where you really are. Hover a city for a tooltip and an animated route
  from where you stand; click an awakened one to travel. Code: Common/Systems/WaystoneMap.cs.
- New cities get all of this when the world is created. Worlds made with an older version get it once when you load
  them: the waystones and fountains are placed in free spots (Wardens appear when you come near a city).
- Sprites: tools/make_city_sprites.py. The fountain and waystone are Content/Tiles/AmbrosiaFountain.png and
  CelestialWaystone.png.

## 0.15
- The Human Self is now a free-moving chaos boss. It flies around you and cycles through five attacks: rings of
  bolts that speed up, three dashes, a rain of bolts from above, aimed fans of bolts, and a warp next to you that ends
  in a burst. Below half health the attacks get denser and faster.
- It has 4x your health (HealthMultiplier), and exactly your defence and damage reduction, but its damage is only 40% of your strongest hotbar weapon.
- Killing it releases its chaos: fireworks of colour and screen shake, a white flash, then the screen goes black with
  "YOUR CHAOS IS RELEASED". The words fade out, and as they do you die (Hardcore characters are left on 1 life), so you
  see the death screen. When you respawn you get the Chaos Soul.
- Multiplayer: its look (armour, hair, dyes) flashes between everyone in the world, and its health, defence and damage
  come from the strongest person (health + defence + best weapon). It attacks whoever is closest and only goes away
  when everyone is dead.
- In a group everyone gets the chaos effect and the black screen, which reads "YOUR GROUP'S CHAOS HAS BEEN RELEASED".
  Only whoever landed the killing blow dies and gets the Chaos Soul. (A kill by damage over time gives no soul.)
- Tuning: DamageScale and the attack lengths at the top of Content/NPCs/Bosses/HumanSelf.cs, the finale timings at
  the top of Common/Players/ScribePlayer.cs.

## 0.14
- New twin boss between the Fallen City and the Hellbreach: Metatron and Samael, the Twin Scribes.
  Summon: Blank Ledger (10 Angel Dust + 10 Dust of Despair, anvil), used on the surface between the two biomes.
  Whichever survives takes the other's power. Drops: The Unwritten Page, Quill of Dualities, one Shattered Seal.
- New boss: the Human Self. Summon: Cracked Mirror (20 Glass + 5 Angel Dust + 5 Dust of Despair, altar), after the
  Scribes. Beating it kills you too (Hardcore characters are left on 1 life) and you wake with a Chaos Soul.
- Gate keys can be crafted at a Demon or Crimson Altar: Shattered Seal + Chaos Soul + 3 Angel Souls (Heaven)
  or 3 Devil Souls (Hell).
- Tuning numbers are at the top of each class in Content/NPCs/Bosses/TwinScribes.cs.

## 0.13
- New boss in the Hellbreach: Abaddon, The Keybearer of the Pit.
  Summon: Rusted Pit Seal (15 Dust of Despair + 8 Irite Ore, anvil), used inside the Hellbreach.
  Phase 1: two key cleaves with locust rifts, then a chain tether to the planted key. Phase 2 (half life): rising
  ash floods the arena and he ambushes from hanging chains.
- Drops: Key to the Bottomless Pit (swing, or right click to throw it) and Shackles of the Abyss.
- Tuning numbers are at the top of Content/NPCs/Bosses/Abaddon.cs.

## 0.12
- New boss in the Fallen City: Ophanim, The Shattered Throne.
  Summon: Cracked Chariot Wheel (15 Angel Dust + 8 Fulmenite Ore, anvil), used inside the Fallen City.
  Phase 1: laser grid, wheel of holy fire, eye volley, always in that order. Phase 2 (half life): two broken rings
  act as buzzsaws, and ground slams throw waves of golden glass.
- Drops: The Compass of Order (summon weapon) and the Wing of the Fallen Chariot (fast wings, hold Down + Jump to hover).
- Tuning numbers are at the top of Content/NPCs/Bosses/Ophanim.cs.

## 0.11
- Fallen City and Hellbreach enemies are much tougher: double life, more damage and defense, less knockback,
  flyers are faster and lunge, and hits can slow (Heaven) or burn (Hell).
- New drops: Angel Dust / Dust of Despair (50%, 3-5) and Angel Soul / Devil Soul (1 in 50).
- Ten sets of wings, one per ore: 20 ore + 50 dust + 5 souls at an anvil.

## 0.10
- Ore progression through the evil pickaxes: only a Deathbringer Pickaxe (Crimtane) or Nightmare Pickaxe (Demonite) can break the first Heaven ore (Fulmenite) and the first
  Hell ore (Irite). Each ore's own pickaxe then breaks the next tier of both sides (see ORES.md).
- Every ore is now stronger than the last: pickaxe power needed 65 / 70 / 75 / 80 / 85, tougher to mine, and rarer in the world.
- All ten ores craft (at an anvil, no bars) into their own gear: Pickaxe, Axe, Hammer, Sword, Bow, Staff, Helmet,
  Breastplate and Leggings, 90 items with their own sprites, effects and armor set bonuses.
- New projectile: a glowing bolt for each ore's staff.
- Ores can no longer be destroyed with explosives.
- Ore veins are weighted by tier (needs a new world).

## 0.9
- City of Hell is scattered into smaller districts at varied heights (needs a new world).
- Devils and enemies now appear in the open parts of Hell, outside the city.

## 0.8
- Hellbreach: a wide solid band with a winding main cave, side caves and ore in the walls.
- Fallen City: crater filled in, fallen cities buried underground. Needs a new world.

## 0.7
- Heaven and Hell walls are see-through and no longer made of blocks, so they cut nothing.
- Opening Hell's gate no longer digs through the ash beneath it.
- Hellbreach: wider, winds more, and bursts open only at the ground.
- Fallen City: wider biome and crater. Needs a new world.

## 0.6
- Fallen City: tilted cities falling from the sky into a shaft about 320 blocks deep.
- Hellbreach: a rift from the bottom of the world to the top.
- Scrolling and underground backgrounds for both. Needs a new world.

## 0.5
- New surface biome: the Fallen City, with 3 angelic enemies and 5 new pre-hardmode ores.
- New surface biome: the Hellbreach, with 3 hellish enemies and 5 new pre-hardmode ores.
- Both need a new world.

## 0.4
- Angels and devils walk through closed doors.

## 0.3
- Angels now walk as well as fly.
- Devils prowl Hell: torn wings, broken horn, dark red aura, walking and flying. They do not attack.

## 0.2
- Now labelled Scripture Beta.
- Includes the new backgrounds, altar and shrine, Zion in the middle of Heaven, walk-through lamp posts,
  Harpies from Heaven's gate (Wyverns in Expert) and the angels.
