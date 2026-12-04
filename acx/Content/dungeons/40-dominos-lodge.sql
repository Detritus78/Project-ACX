-- Project ACX (2026-12-04): retail's "Domino's Lodge, Cragstone" portal (7582, level 50), never placed in retail, goes in
-- near Cragstone as the way to Aerlinthe Island now that Concordia's Aerlinthe portal is gone (JJ: "lets find a place to
-- put the dominos lodge. I like that idea"). It leads into the golem dungeon 0x02EC, whose Western / Eastern Aerlinthe
-- Island portals reach the island (the Behemoth of Tenkarrdun, the Black Boulder). Untieable like every retail way to
-- Aerlinthe (JJ: "make it untieable"): PortalBitmask 49 = Unrestricted | NoSummon | NoRecall, as on the island portals.
-- Placed where JJ stood, 2 clicks south-east of Cragstone (23.8N 49.9E). The lore is ACX's own (retail had none for it).
-- Re-runnable.
DELETE FROM weenie_properties_int WHERE object_Id = 7582 AND type = 111;
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (7582, 111, 49);

-- the lore, on the portal (appraise it)
DELETE FROM weenie_properties_string WHERE object_Id = 7582 AND type = 16;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (7582, 16,
    'Domino was a Cragstone stonecutter who swore the black rocks the golems shed were worth more than any gem. He dug his lodge into this hillside chasing a seam of them, until one night his pick broke into a tunnel no human hand had cut: smooth, warm, and lit by veins of magma. The golems came up out of it the next morning, and Domino was never seen again. Cragstone folk say the tunnels run beneath the sea all the way to Aerlinthe, the buried port of the Lady Aerfalle, and that the golems are only walking home.');

-- the placement (JJ 2026-12-04: "lets drop one here": 0xBD9D0031 [144.537338 23.126814 1.905000] -0.956503 0 0 0.291723)
DELETE FROM landblock_instance WHERE guid = 0x7BD9D000;
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child)
VALUES (0x7BD9D000, 7582, 0xBD9D0031, 144.537338, 23.126814, 1.905, -0.956503, 0, 0, 0.291723, 0);
