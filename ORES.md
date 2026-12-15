# Ores and ore gear

Ten pre-hardmode ores, five in the Fallen City (Heaven) and five in the Hellbreach (Hell). Each tier is harder to
mine and gives stronger gear than the last. Crimtane is the key to the whole chain.

## How progression works
1. A **Deathbringer Pickaxe** (Crimtane, Crimson worlds) or a **Nightmare Pickaxe** (Demonite, Corruption worlds) is the only tool that can break tier 1: **Fulmenite** (Heaven) and **Irite** (Hell).
2. Craft that ore into its own pickaxe (plus armor, tools and weapons) at an **anvil**. There are no bars; the ore is the ingredient.
3. The tier 1 pickaxe can break tier 2 ore of both sides, the tier 2 pickaxe breaks tier 3, and so on up to tier 5.
4. Ores can't be blown up with bombs, and other pickaxes (even stronger ones) are refused until the chain is followed.
   A "Needs ..." message appears when the wrong tool is used.

Either evil world works: both pickaxes count the same. Set `OreGateSystem.AllowNightmare = false` (Common/Systems/OreGate.cs) for Crimtane only,
or `OreGateSystem.Strict = false` to switch the chain off and let pick power alone decide.

## The ores
| Tier | Heaven ore | Hell ore | Pick power needed | Hardness | Tool needed | Rarity in world |
|---|---|---|---|---|---|---|
| 1 | Fulmenite (Lightning) | Irite (Wrath) | 65 | 2 | Deathbringer or Nightmare Pickaxe | very common |
| 2 | Aquavite (Living Water) | Cindrite (Drought) | 70 | 2.5 | Tier 1 pickaxe | common |
| 3 | Agapite (Love) | Malicite (Hatred) | 75 | 3 | Tier 2 pickaxe | normal |
| 4 | Sophite (Wisdom) | Delirite (Folly) | 80 | 3.5 | Tier 3 pickaxe | uncommon |
| 5 | Elpidite (Hope) | Gloomite (Despair) | 85 | 4 | Tier 4 pickaxe | rare |

## Gear (every ore has all nine pieces, 90 items in total)
Pickaxe, Axe, Hammer, Sword, Bow, Staff, Helmet, Breastplate, Leggings. All are crafted from that ore alone at an anvil
(Pickaxe 12, Axe 10, Hammer 10, Sword 18, Bow 16, Staff 16, Helmet 15, Breastplate 25, Leggings 20).

| Tier | Pickaxe power | Axe / Hammer | Sword | Bow | Staff (mana) | Defense (head+body+legs) |
|---|---|---|---|---|---|---|
| 1 | 70 | 70% / 70 | 26 | 15 | 18 (7) | 4+5+3 = 12 |
| 2 | 75 | 75% / 75 | 30 | 17 | 21 (8) | 5+6+4 = 15 |
| 3 | 80 | 80% / 80 | 34 | 19 | 24 (9) | 6+7+5 = 18 |
| 4 | 85 | 85% / 85 | 38 | 21 | 27 (10) | 7+8+6 = 21 |
| 5 | 90 | 90% / 90 | 42 | 23 | 30 (11) | 8+9+7 = 24 |

Heaven and Hell gear of the same tier has the same numbers; what differs is the effect:

| Ore | Sword and staff effect | Full set bonus |
|---|---|---|
| Fulmenite | Shocks enemies with lightning | +15% movement speed, +10% melee speed |
| Aquavite | Slows enemies and restores 1 life on hit | Living water mends you: +2 life regeneration per second |
| Agapite | Charms enemies and restores 2 life on hit | +40 maximum life |
| Sophite | Exposes enemies, lowering their defense | +60 maximum mana, -20% mana cost, +10% magic damage |
| Elpidite | Blesses coin drops and restores 3 life on hit | +10% damage, +8% critical strike chance, 5% damage reduction |
| Irite | Sets enemies ablaze | +15% melee damage, +6% melee critical strike chance |
| Cindrite | Burns enemies with shadow flames | +15% ranged damage, +6% ranged critical strike chance |
| Malicite | Poisons enemies with venom | +15% magic damage, +6% magic critical strike chance, +40 maximum mana |
| Delirite | Confuses enemies | +12% critical strike chance, +8% attack speed |
| Gloomite | Curses enemies with cursed flames | +12% damage, 8% damage reduction |

Bows turn wooden arrows into piercing Jester's Arrows (Heaven) or Fire Arrows (Hell). Staffs fire a glowing bolt of the ore's colour.
All numbers are in `Content/Items/Gear/OreData.cs`.

## Wings
One pair per ore, crafted at an anvil: **20 ore + 50 dust + 5 souls**. Heaven ores take Angel Dust and Angel Souls,
Hell ores take Dust of Despair and Devil Souls.

| Tier | Wings | Flight time | Flight speed |
|---|---|---|---|
| 1 | Fulmenite / Irite | 35 | 4 |
| 2 | Aquavite / Cindrite | 50 | 4.5 |
| 3 | Agapite / Malicite | 65 | 5 |
| 4 | Sophite / Delirite | 80 | 5.5 |
| 5 | Elpidite / Gloomite | 100 | 6.25 |

Drops: the three Fallen City enemies give Angel Dust (50%, 3-5) and Angel Souls (1 in 50); the three Hellbreach
enemies give Dust of Despair and Devil Souls at the same rates. Wing numbers are in `Content/Items/Wings/OreWings.cs`,
drop rates in `Content/NPCs/Enemies/BreachEnemies.cs`. Sprites come from `tools/make_wing_sprites.py`.

## Sprites
All gear sprites are in `Content/Items/Gear` and `Content/Projectiles`, made by `tools/make_gear_sprites.py`. The worn
armor sheets are recolours of tModLoader's ExampleMod templates so they line up with the player. Overwrite any PNG
with your own (same name and size) and it is used as it is.
