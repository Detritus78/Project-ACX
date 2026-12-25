-- Project ACX: Runed weapons players already own lose Biting Strike and Crushing Blow too
-- (Content/chests/20-runed-weapons-no-crits.sql). Run with the server stopped, or with the owners offline and the item cache
-- flushed. Re-runnable.
DELETE f FROM ace_shard.biota_properties_float f JOIN ace_shard.biota b ON b.id = f.object_Id
WHERE f.type IN (136, 147) AND b.weenie_Class_Id IN
    (32974, 32975, 32976, 32977, 32979, 32980, 32981, 32982, 32983, 32985, 41084,
     33203, 33204, 33205, 33207, 33208, 33209, 33210, 33211, 33212, 33213, 41085);
