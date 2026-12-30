-- Project ACX: Singular Obsidian Repository (landblock 039F), JJ 2026-12-29 ("Nah just bump it to 60 seconds").
-- Its fast spawner (6 Rampagers, 4 Tusker Guards, 2 Virindi Masters, 2 Tumideon Hollow Minions in one stretch of rooms) goes from
-- retail's 30-second linkable generator (5086) to retail's 1-minute one (15274). Only this one placed spawner; every other dungeon
-- keeps its own. Its links are by guid and stay as they are.
-- Re-runnable. Live without a restart: clearcache, then the landblock reloads the next time it is empty and loaded again.
UPDATE landblock_instance SET weenie_Class_Id = 15274
WHERE guid = 0x7039F00A AND landblock = 0x039F AND weenie_Class_Id IN (5086, 15274);
