-- Project ACX: Onyx (32) salvage bags that already exist get the state their weenie has again (Content/salvage/
-- 30-salvage-remap.sql, 40-salvage-bag-colors.sql, 70-onyx-nether-rending.sql): offered on melee and missile weapons, usable
-- from the pack onto an item, the Nether Rending use text, red. They were made unused on 2026-12-22
-- (2026-12-22-unused-salvage-bags.sql). Only salvage bags (ClothingBase 0x100003CE). Run against ace_shard with the server
-- stopped (or the owners offline and the item cache flushed); re-runnable.
DROP TEMPORARY TABLE IF EXISTS acx_onyx_bag_items;
CREATE TEMPORARY TABLE acx_onyx_bag_items AS
SELECT m.object_Id AS id FROM biota_properties_int m
JOIN biota_properties_d_i_d c ON c.object_Id = m.object_Id AND c.type = 7 AND c.value = 0x100003CE
WHERE m.type = 131 AND m.value = 32;
DELETE FROM biota_properties_int WHERE type IN (16, 94) AND object_Id IN (SELECT id FROM acx_onyx_bag_items);
INSERT INTO biota_properties_int (object_Id, type, value) SELECT id, 16, 0x80008 FROM acx_onyx_bag_items;
INSERT INTO biota_properties_int (object_Id, type, value) SELECT id, 94, 0x0101 FROM acx_onyx_bag_items;
DELETE FROM biota_properties_string WHERE type = 14 AND object_Id IN (SELECT id FROM acx_onyx_bag_items);
INSERT INTO biota_properties_string (object_Id, type, value) SELECT id, 14, 'Apply this material to a treasure-generated weapon that deals nether damage to imbue it with Nether Rending. Nether Rending gives the weapon the ability to make its opponent vulnerable to nether attacks. The amount of vulnerability depends on the attack skill of the wielder.' FROM acx_onyx_bag_items;
UPDATE biota_properties_int SET value = 14 WHERE type = 3 AND object_Id IN (SELECT id FROM acx_onyx_bag_items);
SELECT COUNT(*) AS bags_updated FROM acx_onyx_bag_items;
