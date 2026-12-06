-- Project ACX: Pyreal Motes from golems (JJ 2026-12-05). The golems that drop a mote 4% of the time (Mist, Nubilous,
-- Coral, Diamond, Plasma, Vapor, Guardian Statue... 42 entries) drop it 5% of the time, the same as the Pyreal, Frost
-- and Dust Golems. The server average over every monster that drops motes is 3.65% (3.04% weighted by spawns).
-- Each mote entry is paired with an empty entry right after it (the two make 100%), so both change: 4/96 -> 5/95.
-- Creatures copy their drop list when they spawn: clearcache, then /reload-landblock (or wait for respawns).
-- Re-runnable.

UPDATE weenie_properties_create_list m
JOIN weenie_properties_create_list n ON n.object_Id = m.object_Id AND n.id = m.id + 1
SET m.shade = 0.05, n.shade = 0.95
WHERE m.weenie_Class_Id = 6353 AND m.destination_Type = 9 AND ROUND(m.shade, 3) = 0.04   -- 6353 Pyreal Mote
  AND n.weenie_Class_Id = 0 AND n.destination_Type = 9 AND ROUND(n.shade, 3) = 0.96;
