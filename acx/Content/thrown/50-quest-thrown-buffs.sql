-- Project ACX (2026-12-28): the quest thrown weapons come up to about +10% over like-for-like loot (JJ: "Lets bring the thrown quest
-- items up", "would be nice if they ended up at the +10% range"). Against loot with one extra (rended, fully tinked, level-grade
-- transfers; /acxgear <wcid> single=1 dummy=1, thrown loot the average of 2,001 rolls) they were -30..-63%. Each gets the special the
-- loot has, Armor Cleaving 62.5%, and Crushing Blow 3x (not the Vortex Thorn: it has Biting Strike 33%); the five still short take a
-- higher damage multiplier. Results with the best imbue and transfers:
--   Storming Portal Axe +11, Vortex Thorn +5, Asmolum's Throwing Dagger +13, Ebon Spine Harpoon +12, Frost Throwing Club +4,
--   Channeling Stone Hatchet +2, Ivory Tooth Dart and Ruddy Tooth Spiketail (x2.4 -> x2.95) +8, Oswald's Throwing Dagger and
--   Lightning Djarid (x2.6 -> x3.0) +7/+8, Discus (x1.7 -> x3.0) +9.
-- Runs after 40-eternal-discus.sql and 45-eternal-unique.sql, which rebuild these weenies. Owned copies:
-- shard-migrations/2026-12-28-quest-thrown-buffs.sql. Re-runnable.
DELETE FROM weenie_properties_float WHERE type IN (155, 136) AND object_Id IN (52732, 52733, 900852, 900935, 900936, 900937, 900938, 900939, 900940, 900941, 900942);
INSERT INTO weenie_properties_float (object_Id, type, value) VALUES
    (52732, 155, 0.625), (52733, 155, 0.625), (900852, 155, 0.625), (900935, 155, 0.625), (900936, 155, 0.625), (900937, 155, 0.625),
    (900938, 155, 0.625), (900939, 155, 0.625), (900940, 155, 0.625), (900941, 155, 0.625), (900942, 155, 0.625),          -- IgnoreArmor (Armor Cleaving)
    (52732, 136, 3), (900852, 136, 3), (900935, 136, 3), (900936, 136, 3), (900937, 136, 3), (900938, 136, 3),
    (900939, 136, 3), (900940, 136, 3), (900941, 136, 3), (900942, 136, 3);                                                -- CriticalMultiplier (Crushing Blow)
DELETE FROM weenie_properties_float WHERE type = 63 AND object_Id IN (900852, 900936, 900937, 900938, 900939);
INSERT INTO weenie_properties_float (object_Id, type, value) VALUES
    (900852, 63, 3.0), (900936, 63, 2.95), (900937, 63, 2.95), (900938, 63, 3.0), (900939, 63, 3.0);                      -- DamageMod
