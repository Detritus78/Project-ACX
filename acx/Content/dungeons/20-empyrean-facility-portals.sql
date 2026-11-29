-- Project ACX (2026-11-28/29): the three Empyrean Facility portals (the Aetheria quest's facility) in Xarabydun, near
-- Cypher the Apprentice, who gives that quest (JJ: "move this portal by the quest giver in xara ... every custom server
-- puts it there"; chose all three). 2026-11-29 JJ moved them to the spot he stood on, 0x934B000B [46.10 60.44 15.04]:
-- a row 4 m apart across the way he faced (south-south-east), the Middle Level on his spot, all facing that way.
-- The originals stay where they are (Upper Level at 46.2S 71.8W, Middle and Lower Level inside the facility). Same
-- weenies, so the same level limits: Upper 75, Middle 150, Lower 225. Reload landblock 934B after applying. Re-runnable.

DELETE FROM landblock_instance WHERE guid BETWEEN 0x7934BF10 AND 0x7934BF12;
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child) VALUES
    (0x7934BF10, 42711, 0x934B0013, 49.79, 58.91, 14.914, 0.195631, 0, 0, 0.980678, 0),  -- Upper Level
    (0x7934BF11, 42713, 0x934B000B, 46.09, 60.44, 15.042, 0.195631, 0, 0, 0.980678, 0),  -- Middle Level
    (0x7934BF12, 42712, 0x934B000B, 42.40, 61.98, 15.170, 0.195631, 0, 0, 0.980678, 0);  -- Lower Level
