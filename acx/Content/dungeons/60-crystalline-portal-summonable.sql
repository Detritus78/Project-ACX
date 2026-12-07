-- Project ACX (2026-12-06): the Crystalline Portal outside (40156, 17.0S 61.3W, level 70, into 0x00C7 where nearly every
-- monster drops tier 6 loot) can be summoned (JJ: "yes make it summonable"). Retail had PortalBitmask 17 = Unrestricted |
-- NoSummon; now 1 = Unrestricted (still tieable, as before). Re-runnable.
DELETE FROM weenie_properties_int WHERE object_Id = 40156 AND type = 111;
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (40156, 111, 1);
