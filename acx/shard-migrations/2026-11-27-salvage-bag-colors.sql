-- Project ACX: salvage bags that already exist get the colour of their skill (Content/salvage/40-salvage-bag-colors.sql):
-- a bag's PaletteTemplate (PropertyInt 3) by its material (PropertyInt 131). Only salvage bags (ItemType 0x40000000,
-- ClothingBase 0x100003CE). Run against ace_shard with the owners offline (then flush the item cache); re-runnable.
UPDATE biota_properties_int p
JOIN biota_properties_int m ON m.object_Id = p.object_Id AND m.type = 131
JOIN biota_properties_d_i_d c ON c.object_Id = p.object_Id AND c.type = 7 AND c.value = 0x100003CE
SET p.value = CASE WHEN m.value IN (48, 46, 24, 12, 77, 73, 69) THEN 14
                   WHEN m.value IN (32, 43, 45) THEN 4   -- no use since 2026-12-22 (2026-12-22-unused-salvage-bags.sql)
                   WHEN m.value IN (44, 71) THEN 8
                   WHEN m.value = 42 THEN 2
                   WHEN m.value = 6 THEN 13 END
WHERE p.type = 3 AND m.value IN (48, 46, 24, 12, 32, 43, 45, 77, 73, 69, 44, 71, 42, 6);
