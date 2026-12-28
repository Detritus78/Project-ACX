-- Project ACX: Runed weapons players already own get Crushing Blow back too: 3x, the Poniards 2x
-- (Content/chests/21-runed-weapons-crushing-blow.sql). Run with the server stopped, or with the owners offline and the item cache
-- flushed. Re-runnable.
DELETE f FROM ace_shard.biota_properties_float f JOIN ace_shard.biota b ON b.id = f.object_Id
WHERE f.type = 136 AND b.weenie_Class_Id IN
    (32974, 32975, 32976, 32977, 32979, 32980, 32981, 32982, 32983, 32985, 41084,
     33203, 33204, 33205, 33207, 33208, 33209, 33210, 33211, 33212, 33213, 41085);
INSERT INTO ace_shard.biota_properties_float (object_Id, type, value)
SELECT b.id, 136, CASE WHEN b.weenie_Class_Id IN (32985, 33208) THEN 2 ELSE 3 END FROM ace_shard.biota b
WHERE b.weenie_Class_Id IN
    (32974, 32975, 32976, 32977, 32979, 32980, 32981, 32982, 32983, 32985, 41084,
     33203, 33204, 33205, 33207, 33208, 33209, 33210, 33211, 33212, 33213, 41085);
