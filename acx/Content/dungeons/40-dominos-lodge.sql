-- Project ACX (2026-12-04): retail's "Domino's Lodge, Cragstone" portal (7582, level 50), never placed in retail, goes in
-- near Cragstone as the way to Aerlinthe Island now that Concordia's Aerlinthe portal is gone (JJ: "lets find a place to
-- put the dominos lodge. I like that idea"). It leads into the golem dungeon 0x02EC, whose Western / Eastern Aerlinthe
-- Island portals reach the island (the Behemoth of Tenkarrdun, the Black Boulder). Untieable like every retail way to
-- Aerlinthe (JJ: "make it untieable"): PortalBitmask 49 = Unrestricted | NoSummon | NoRecall, as on the island portals.
-- Placed in the beached wyrm on the shore south-east of Cragstone (24.0N 49.2E). The lore is ACX's own (retail had none for it).
-- Re-runnable.
DELETE FROM weenie_properties_int WHERE object_Id = 7582 AND type = 111;
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (7582, 111, 49);

-- the name (JJ 2026-12-04: "lets name the pathway Domino's folly"); retail called it "Domino's Lodge, Cragstone"
DELETE FROM weenie_properties_string WHERE object_Id = 7582 AND type = 1;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (7582, 1, 'Domino''s Folly');

-- the lore, on the portal (appraise it). JJ 2026-12-04: the beached wyrm on the shore below (retail ruin models, no lore of
-- their own) bored the tunnel; the old folk of Cragstone killed it and sealed the way; nobody comes back: "leave it a mystery"
DELETE FROM weenie_properties_string WHERE object_Id = 7582 AND type = 16;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (7582, 16,
    'In the early years of Cragstone, a stonecutter named Domino swore the black rocks the golems shed were worth more than any gem. He built his lodge on this beach and dug beneath it, chasing a seam of them, until his pick broke into a tunnel no human hand had cut: round, warm, and lit by veins of magma. What had bored it came up after him. The burning wyrm scattered Domino and his lodge across the sand, and only the old folk of Cragstone, standing together on the beach, brought it down. Its carcass lies here in the surf to this day, and the way down now runs through its belly. Cragstone sealed it with wards that open only for the greatest of warriors. Many have gone through since. None has ever come back.');

-- the placement: in the beached wyrm's belly on the shore (JJ 2026-12-04: "Right in the belly of the beast"; first placed
-- on the hill at 0xBD9D0031, guid 0x7BD9D000). 0x7BC9D100: the landblock's retail placements use 0x7BC9D000-006
DELETE FROM landblock_instance WHERE guid IN (0x7BD9D000, 0x7BC9D100);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child)
VALUES (0x7BC9D100, 7582, 0xBC9D003C, 180.756958, 87.178589, 1.105, 0.257846, 0, 0, 0.966186, 0);

-- the landing: retail's destination (0x02EC0133 [40 0 0]) is outside that cell, a black void (JJ 2026-12-04: "its a black
-- area"). Never placed in retail, so never fixed. Now the floor of the dungeon's first cell, 0x02EC0101 [40 -100 -12]
-- (cell origin from client_cell_1.dat).
UPDATE weenie_properties_position SET obj_Cell_Id = 0x02EC0101, origin_X = 40, origin_Y = -100, origin_Z = -11.995,
    angles_W = 1, angles_X = 0, angles_Y = 0, angles_Z = 0
WHERE object_Id = 7582 AND position_Type = 2;
