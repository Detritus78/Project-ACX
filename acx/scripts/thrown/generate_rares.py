#!/usr/bin/env python3
"""Writes acx/Content/thrown/60-rare-thrown-and-bombs.sql: the ten rare thrown weapons and bombs (AcxThrownWcids, AcxBombWcids)."""
import os

DM, SK, BD, BT = 4400, 4417, 5183, 4661          # Defender, Swift Killer, Blood Drinker (auras), Epic Blood Thirst
MWM, EMW, ALC, EAL = 4522, 4713, 4506, 4683      # Missile Weapon / Alchemy Mastery and their epics
SLASH, PIERCE, BLUDGE, COLD, FIRE, ACID, ELEC = 1, 2, 4, 8, 16, 32, 64
GLOW = {SLASH: 1024, PIERCE: 2048, BLUDGE: 512, COLD: 128, FIRE: 32, ACID: 256, ELEC: 64}
REND = {SLASH: 8, PIERCE: 16, BLUDGE: 32, ACID: 64, COLD: 128, ELEC: 256, FIRE: 512}

# wcid, class name, name, type, setup, icon, scale, speed, damage, damage mod, spells, slayer, story
THROWN = [
 (900960, 'magistratescoin', "Magistrate's Coin", SLASH, 0x02000974, 0x06001E8F, 0.75, 20, 67, 2.9, [DM, SK, BD, BT, MWM, EMW, 4616, 4462], None,
  "A magistrate of Yaraq settled every dispute with the toss of a coin, until the merchants learned to bribe the man who kept it. So he had a new one cast, too large to palm and too heavy to cheat, with an edge that would take the fingers of anyone who tried. Both sides are the same. He said that he had never needed the coin to tell him who was lying."),
 (900961, 'bristlebacksrevenge', "Bristleback's Revenge", PIERCE, 0x02000112, 0x06001312, 0.75, 20, 67, 2.9, [DM, SK, BD, BT, MWM, EMW, 4560, 4226], (8, 1.2),
  "The rulers of Milantos have always hunted the Bristleback Boar as a ritual of manhood. One prince threw his spear, missed, and was carried home with this tusk still in him. His father had it pulled out, balanced and sharpened, and gave it back to him so that he would remember which of the two had the better aim."),
 (900962, 'gotrokswelcome', "Gotrok's Welcome", BLUDGE, 0x0200163A, 0x06001D63, 1.4, 20, 67, 2.9, [DM, SK, BD, BT, MWM, EMW, 4496, 3965], (2, 1.2),
  "The Gotrok Lugians greet every visitor to their halls in the same way, and from a great distance. Most of their welcomes are left where they land. This one was thrown each morning at the Banderlings who camped below the gate, and carried back up the mountain each night, until there were no more Banderlings. The Lugian who threw it is said to have missed them."),
 (900963, 'firebirdstalon', "Firebird's Talon", FIRE, 0x02000A18, 0x0600201B, 0.7, 20, 67, 2.9, [DM, SK, BD, BT, MWM, EMW, 4468, 4675], None,
  "The monks who tend the temples of the Phoenix say that the Firebird of Splendor sheds its talons once in a hundred years, and that each one still remembers how to fall upon its prey. The Sho do not agree on whether this is a true talon or a clever piece of glass. Nobody it has struck has offered an opinion."),
 (900964, 'winterofvessenjhe', "Winter of Vessenjhe", COLD, 0x020003F4, 0x06002980, 0.35, 20, 67, 2.9, [DM, SK, BD, BT, MWM, EMW, 4466, 4676], None,
  "One winter on the high steppes of Vessenjhe did not end when it should have. The Souia-Vey waited until midsummer, then rode out to look for it, and found this lying in a hollow with the snow still falling around it. They rolled it off a cliff, and spring arrived that afternoon. It has been thrown at a great many things since. It has never melted."),
]
BOMBS = [
 (900965, 'emberoftirethas', "Ember of Tirethas", FIRE, 0x02000C00, 0x060064DE, 0.9, 20, 72, 2.9, [DM, SK, BD, BT, ALC, EAL, 4468, 4688], None,
  "On the night that Tirethas burned, a jeweler caught the last coal of her shop in an iron cage, so that she would have something to start again with. It never went out. Her family kept it for nine generations, and built nine houses. It is said that every one of them was careful with it, and that every one of them, in the end, dropped it."),
 (900966, 'heartofkaruz', "Heart of Karuz", ACID, 0x02001073, 0x060018DD, 0.6, 20, 72, 2.9, [DM, SK, BD, BT, ALC, EAL, 4460, 4673], (14, 1.2),
  "Karuz, sorcerer-king of Milantos, sought eternal life in the blood of other men. The hero Brador put an end to his search, but when the king's servants came to burn the body, they found that the heart would neither burn nor stop. It has beaten ever since, and what it pumps will eat through steel. Perhaps he found what he was looking for."),
 (900967, 'wrathoftheironsea', "Wrath of the Ironsea", ELEC, 0x02001072, 0x06006817, 0.6, 20, 72, 2.9, [DM, SK, BD, BT, ALC, EAL, 4470, 4679], None,
  "Sailors of the Ironsea say that a storm can be caught, if one has a strong enough glass and nothing left to lose. The Sword Squall pirates are said to have kept three. The first sank the ship that carried it. The second sank the ship it was thrown at, and the one that threw it. This would be the third."),
 (900968, 'hailofmaleksoros', "Hail of Maleksoros", PIERCE, 0x020011EB, 0x06006D9E, 0.6, 20, 72, 2.9, [DM, SK, BD, BT, ALC, EAL, 4472, 4558], None,
  "Before Maleksoros was the founder of an empire, he was a warlord with a great many walls in his way. His engineers packed hollow stones with flint and iron and sent them over the top. It is written that the city of Tirethas opened its gates after the first volley, and asked only that there not be a second."),
 (900969, 'renarislastcall', "Renari's Last Call", BLUDGE, 0x02000EC9, 0x06001E9B, 0.8, 20, 72, 2.9, [DM, SK, BD, BT, ALC, EAL, 4464, 4498], None,
  "Count Renari liked to fight within arm's reach, and to drink within arm's reach of the cask. During the siege of his own hall, when the wine was gone and the door was giving way, he had his last stein filled with something his alchemist had been told never to make again. He toasted his guests, and then he served them."),
]

q = lambda s: "'" + s.replace("'", "''") + "'"
out = ["""-- Project ACX (2027-01-01): rare thrown weapons and bombs (JJ: "can we make up our own rare weapons? I see that they have
-- everything covered but thrown weapons and bombs", "Lets build out the bomb and TW rares. Keep with the theme of how the
-- others are named now ... make them all look unique in some way. No nether weapons stick to the same pattern the others have",
-- "consider how it will look in retail too"). Five of each, as retail has five of each missile family: one damage type each, that
-- type's rend (a bomb takes none: its vulnerability is its rend, AcxBombWcids), eight level VIII spells and Epic cantrips, no
-- wield requirement (bombs: specialized Alchemy, as every bomb), Value 50,000. Retail's rare icon backing, mana and spellcraft.
-- Looks are retail's own models and icons, none of them another weapon a player throws, so every client draws them.
-- Armor Cleaving on all ten, as on every rare (quest-weapons/40-rare-weapons.sql). Bench (/acxgear <wcid> 275 wield=385 single=1
-- dummy=1 cantrips=0, 2027-01-01), hits to kill against rended, fully tinked loot: thrown +68%, the level of retail's missile
-- rares, and +14% with one extra on the loot. Bombs (debuff=1, against a loot bomb's 72 / 2.95 on the same bomb, so that both have
-- the Alchemy spells): +58%, and +13% with Armor Cleaving on the loot. Level 200: thrown +83%, +24% with one extra.
-- They roll with the 61 weapon rares (LootGenerationFactory_Rare) and swap with them: the Emissary of Asheron and the Rare
-- Weapon Vendor (economy/30-rare-weapon-swap.sql).
--   900960-900964 thrown, 900965-900969 bombs (AcxThrownWcids.IsRare, AcxBombWcids.IsRare).
-- Generated by acx/scripts/thrown/generate_rares.py. Re-runnable. Restart the server after applying.

DELETE FROM weenie WHERE class_Id BETWEEN 900960 AND 900969;
"""]
def rows(table, cols, vals):
    out.append(f"INSERT INTO {table} ({cols}) VALUES\n    " + ",\n    ".join(vals) + ";\n")
# Every model's effect matches its damage type (JJ 2027-01-01: "I think you have some of the designs mixed up they need to match
# their element"): the talon, the caged ember, the two star orbs, the spiked orb and the stein have theirs built
# in; the rock has none. AcxAuraScript and AcxAuraScript2 where the model has none of its own. Pyreal 0.6.5 drops every script the server sends,
# so a model with the right effect built in is better where there is one.
AURA = {900961: {30001: 0x330011C8},                       # tusk: the Bloodletting Kukri's drops
        900960: {30001: 0x33000E82},                       # discus: the Slicing Orb's, retail's slash
        900964: {30001: 0x33000373, 30002: 0x33000E7E},    # ice: the Frost Shouken's frost and mist, the Freezing Orb's blue (the model is the Frost Blast spell's)
        900966: {30001: 0x33000398},                       # heart: the Acid Shouken's falling drops and fumes, over the orb's own green
        900967: {30001: 0x330003BD}}                       # storm glass: the Lightning Shouken's, over the orb's own blue
# the rock Lugians throw sits above the thumb; the Monouga Skull's shape has the palm behind it, and takes that rock's own surface
TEXTURE = {900962: (0x05002D0D, 0x05000E21)}
SOUND = {900960: 0x20000064}                               # the Discus's own ("its animation and sound is cool")
for bomb, group in ((False, THROWN), (True, BOMBS)):
    for n, (w, cls, name, typ, setup, icon, scale, speed, dmg, mod, spells, slayer, story) in enumerate(group):
        out.append(f"-- {name}")
        rows("weenie", "class_Id, class_Name, type, last_Modified", [f"({w}, 'acx-rare-{cls}', 4, NOW())"])
        rows("weenie_properties_string", "object_Id, type, value", [f"({w}, 1, {q(name)})", f"({w}, 16, {q(story)})"])
        ints = {1: 256, 5: 50, 8: 90, 9: 4194304, 11: 1, 12: 1, 13: 50, 14: 90, 15: 50000, 16: 1, 17: 310 + w - 900960, 18: GLOW[typ], 19: 50000, 26: 1, 44: dmg,
                45: typ, 46: 128, 48: 38 if bomb else 47, 49: speed, 51: 2, 93: 132116, 106: 350, 107: 2000, 108: 2000, 109: 0, 151: 2, 169: 118162702, 265: 41, 319: 50, 320: 1, 353: 10}
        if not bomb: ints[179] = REND[typ]
        else: ints.update({158: 8, 159: 38, 160: 3})
        if slayer: ints[166] = slayer[0]
        rows("weenie_properties_int", "object_Id, type, value", [f"({w}, {k}, {v})" for k, v in sorted(ints.items())])
        rows("weenie_properties_int64", "object_Id, type, value", [f"({w}, 4, 0)", f"({w}, 5, 2000000000)"])
        fl = {5: -0.033, 21: 0, 22: 0.25, 26: 20, 29: 1.18, 39: scale, 62: 1, 63: mod, 78: 1, 79: 0}
        if slayer: fl[138] = slayer[1]
        fl[155] = 1   # Armor Cleaving, as every rare weapon has (quest-weapons/40-rare-weapons.sql)
        rows("weenie_properties_float", "object_Id, type, value", [f"({w}, {k}, {v})" for k, v in sorted(fl.items())])
        rows("weenie_properties_bool", "object_Id, type, value", [f"({w}, {k}, {v})" for k, v in ((1, 0), (11, 1), (13, 1), (14, 1), (17, 1), (19, 1), (22, 1), (63, 1), (100, 0))])
        did = {1: setup, 3: SOUND.get(w, 0x20000014), 8: icon, 22: 0x3400002B, 36: 0x0E000012, 46: 0x38000032, 52: 0x06005B0C}
        did.update(AURA.get(w, {}))
        rows("weenie_properties_d_i_d", "object_Id, type, value", [f"({w}, {k}, {v})" for k, v in sorted(did.items())])
        if w in TEXTURE: rows("weenie_properties_texture_map", "object_Id, `index`, old_Id, new_Id", [f"({w}, 0, {TEXTURE[w][0]}, {TEXTURE[w][1]})"])
        rows("weenie_properties_spell_book", "object_Id, spell, probability", [f"({w}, {s}, 2)" for s in spells])
open(os.path.join(os.path.dirname(__file__), "../../Content/thrown/60-rare-thrown-and-bombs.sql"), "w").write("\n".join(out))
