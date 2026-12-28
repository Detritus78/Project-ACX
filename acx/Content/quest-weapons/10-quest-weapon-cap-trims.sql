-- Project ACX (2026-12-27): quest weapons may kill at most 10% faster than like-for-like loot (same class, damage type and
-- wield; rended, one extra, fully tinked; JJ: "Lets go with the 10%"). Three cheap, farmable ones were well over on the dummy
-- bench (/acxgear <wcid> single=1 dummy=1, 20,000 swings, loot the median of 2,001 rolls); each loses one whole special
-- (JJ: "Lets nerf the 3 like you suggest"):
--   Enhanced Basalt Blade (33946): Biting Strike 30% removed, keeps its Fire cleave: +58% -> -2%
--   Enhanced Serpent's Fang (33942): Crushing Blow 4x -> 2x, keeps its Acid cleave: +47% -> -1% (JJ 12-28 "Yes, CB 2x"; removing it
--     outright left it at -21%; its Corrosive Flash on hit isn't counted by the bench, so a little better in game)
--   Burnja's Board with Nails (35407, wield 250): Biting Strike 33% removed, keeps Armor Cleaving: +28% -> -11%
-- Nobody on Live owned one (checked 12-27), so no shard migration. Re-runnable.
DELETE FROM weenie_properties_float WHERE type = 147 AND object_Id IN (33946, 35407);   -- CriticalFrequency (Biting Strike)
DELETE FROM weenie_properties_float WHERE type = 136 AND object_Id = 33942;              -- CriticalMultiplier (Crushing Blow)
INSERT INTO weenie_properties_float (object_Id, type, value) VALUES (33942, 136, 2);      -- ... back at 2x
