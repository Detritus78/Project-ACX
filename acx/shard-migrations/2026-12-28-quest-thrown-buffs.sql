-- Project ACX: quest thrown weapons players already own get the same buffs (Content/thrown/50-quest-thrown-buffs.sql): Armor Cleaving
-- 62.5%, Crushing Blow 3x (not the Vortex Thorn), and the higher damage multiplier on the Discus, Ivory Tooth Dart, Ruddy Tooth Spiketail,
-- Oswald's Throwing Dagger and Lightning Djarid. Run with the server stopped (or the owners offline and the item cache flushed), with
-- ace_shard as the default database. Re-runnable.
DELETE f FROM biota_properties_float f JOIN biota b ON b.id = f.object_Id
WHERE f.type IN (155, 136) AND b.weenie_Class_Id IN (52732, 52733, 900852, 900935, 900936, 900937, 900938, 900939, 900940, 900941, 900942);
INSERT INTO biota_properties_float (object_Id, type, value)
SELECT b.id, 155, 0.625 FROM biota b WHERE b.weenie_Class_Id IN (52732, 52733, 900852, 900935, 900936, 900937, 900938, 900939, 900940, 900941, 900942);
INSERT INTO biota_properties_float (object_Id, type, value)
SELECT b.id, 136, 3 FROM biota b WHERE b.weenie_Class_Id IN (52732, 900852, 900935, 900936, 900937, 900938, 900939, 900940, 900941, 900942);
DELETE f FROM biota_properties_float f JOIN biota b ON b.id = f.object_Id WHERE f.type = 63 AND b.weenie_Class_Id IN (900852, 900936, 900937, 900938, 900939);
INSERT INTO biota_properties_float (object_Id, type, value)
SELECT b.id, 63, CASE WHEN b.weenie_Class_Id IN (900936, 900937) THEN 2.95 ELSE 3.0 END FROM biota b WHERE b.weenie_Class_Id IN (900852, 900936, 900937, 900938, 900939);
