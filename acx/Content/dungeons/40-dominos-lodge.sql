-- Project ACX (2026-12-04): retail's "Domino's Lodge, Cragstone" portal (7582, level 50), never placed in retail, goes in
-- near Cragstone as the way to Aerlinthe Island now that Concordia's Aerlinthe portal is gone (JJ: "lets find a place to
-- put the dominos lodge. I like that idea"). It leads into the golem dungeon 0x02EC, whose Western / Eastern Aerlinthe
-- Island portals reach the island (the Behemoth of Tenkarrdun, the Black Boulder). Untieable like every retail way to
-- Aerlinthe (JJ: "make it untieable"): PortalBitmask 49 = Unrestricted | NoSummon | NoRecall, as on the island portals.
-- Placed where JJ stood, 2 clicks south-east of Cragstone (23.8N 49.9E). The lore is ACX's own (retail had none for it).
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
    'In the early years of Cragstone, a stonecutter named Domino swore the black rocks the golems shed were worth more than any gem. He dug his lodge into this hillside chasing a seam of them, until his pick broke into a tunnel no human hand had cut: round, warm, and lit by veins of magma. What had bored it came up after him. The burning wyrm scattered Domino and his lodge across the hill, and only the old folk of Cragstone, standing together on the beach, brought it down. Its carcass lies in the surf below to this day. They sealed the way down with wards that open only for the greatest of warriors. Many have gone through since. None has ever come back.');

-- the placement (JJ 2026-12-04: "lets drop one here": 0xBD9D0031 [144.537338 23.126814 1.905000] -0.956503 0 0 0.291723)
DELETE FROM landblock_instance WHERE guid = 0x7BD9D000;
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child)
VALUES (0x7BD9D000, 7582, 0xBD9D0031, 144.537338, 23.126814, 1.905, -0.956503, 0, 0, 0.291723, 0);
