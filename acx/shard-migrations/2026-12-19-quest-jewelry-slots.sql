-- Project ACX: quest jewelry players already own gets its spell transfer slots
-- (Content/spell-extraction/40-quest-jewelry-slots.sql: the slots come from each piece's weenie). Run with the server
-- stopped, or with the owners offline and the item cache flushed. Re-runnable; transfers already made stay.
INSERT INTO ace_shard.biota_properties_int (object_Id, type, value)
SELECT b.id, 30002, w.value FROM ace_shard.biota b
JOIN ace_world.weenie_properties_int w ON w.object_Id = b.weenie_Class_Id AND w.type = 30002
JOIN ace_world.weenie_properties_int t ON t.object_Id = b.weenie_Class_Id AND t.type = 1 AND t.value = 8
ON DUPLICATE KEY UPDATE value = w.value;
