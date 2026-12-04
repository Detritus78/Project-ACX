-- Project ACX (2026-12-04): retail's "Domino's Lodge, Cragstone" portal (7582, level 50), never placed in retail, goes in
-- near Cragstone as the way to Aerlinthe Island now that Concordia's Aerlinthe portal is gone (JJ: "lets find a place to
-- put the dominos lodge. I like that idea"). It leads into the golem dungeon 0x02EC, whose Western / Eastern Aerlinthe
-- Island portals reach the island (the Behemoth of Tenkarrdun, the Black Boulder). Untieable like every retail way to
-- Aerlinthe (JJ: "make it untieable"): PortalBitmask 49 = Unrestricted | NoSummon | NoRecall, as on the island portals.
-- Its placement is added once JJ picks the spot. Re-runnable.
DELETE FROM weenie_properties_int WHERE object_Id = 7582 AND type = 111;
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (7582, 111, 49);
