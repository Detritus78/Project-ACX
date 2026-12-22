-- Project ACX: Onyx (32), Tourmaline (43) and White Jade (45) salvage bags that already exist get the unused state their
-- weenies have (Content/salvage/30-salvage-remap.sql, 40-salvage-bag-colors.sql): no TargetType, not usable, "This item has
-- no apparent use.", grey. Only salvage bags (ClothingBase 0x100003CE). Run against ace_shard with the server stopped (or the
-- owners offline and the item cache flushed); re-runnable.
DROP TEMPORARY TABLE IF EXISTS acx_unused_bag_items;
CREATE TEMPORARY TABLE acx_unused_bag_items AS
SELECT m.object_Id AS id FROM biota_properties_int m
JOIN biota_properties_d_i_d c ON c.object_Id = m.object_Id AND c.type = 7 AND c.value = 0x100003CE
WHERE m.type = 131 AND m.value IN (32, 43, 45);
DELETE FROM biota_properties_int WHERE type IN (16, 94) AND object_Id IN (SELECT id FROM acx_unused_bag_items);
INSERT INTO biota_properties_int (object_Id, type, value) SELECT id, 16, 1 FROM acx_unused_bag_items;
DELETE FROM biota_properties_string WHERE type = 14 AND object_Id IN (SELECT id FROM acx_unused_bag_items);
INSERT INTO biota_properties_string (object_Id, type, value) SELECT id, 14, 'This item has no apparent use.' FROM acx_unused_bag_items;
UPDATE biota_properties_int SET value = 4 WHERE type = 3 AND object_Id IN (SELECT id FROM acx_unused_bag_items);
SELECT COUNT(*) AS bags_updated FROM acx_unused_bag_items;
