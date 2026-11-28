-- Project ACX (2026-11-28): Obsidian, the Alchemist's bomb Potency salvage (alchemist/20-obsidian-potency.sql), rolled
-- only on dinnerware and bombs, about 0.3% of non-magic loot and never on magic loot. JJ chose melee weapons
-- (swords, axes, daggers, maces: material code 2, TsysMutationData & 0xFF): 1% of them at T1-2, 2% at T3-4, 3% at T5+
-- (loot above T6 uses the T6 rows), taken only from Gold and Silver ("take it all out of gold and silver").
-- The Metal group (56) is shared by every item kind, so melee weapons get their own copy, group 1056 (any unused id
-- works: LootGenerationFactory.GetMaterialType only looks it up), with Obsidian in it and Gold and Silver lowered by
-- the same amount in their 31:30-ish ratio. Within code 2 Metal is 100% (T1-2), 80% (T3-4), 57% (T5-6) of rolls,
-- so Obsidian's share of the group is 1/1, 2/0.8, 3/0.57 percent. Server loads these tables at startup: restart after
-- applying. Re-runnable.

-- undo the first version (a direct Obsidian base row + group 69)
DELETE FROM treasure_material_base WHERE material_Code = 2 AND material_Id = 69;
DELETE FROM treasure_material_groups WHERE material_Group IN (69, 1056);

-- code 2's Metal row: retail shares, pointed at the melee copy
UPDATE treasure_material_base SET probability = CASE
    WHEN tier IN (1, 2) THEN 1.0 WHEN tier IN (3, 4) THEN 0.8 ELSE 0.57 END, material_Id = 1056
WHERE material_Code = 2 AND material_Id IN (56, 1056);

INSERT INTO treasure_material_groups (material_Group, tier, probability, material_Id)
SELECT 1056, g.tier,
    CASE g.material_Id
        WHEN 60 THEN g.probability - x.share * g.probability / (gs.gold + gs.silver)   -- Gold
        WHEN 63 THEN g.probability - x.share * g.probability / (gs.gold + gs.silver)   -- Silver
        ELSE g.probability END,
    g.material_Id
FROM treasure_material_groups g
JOIN (SELECT 1 tier, 0.01 share UNION ALL SELECT 2, 0.01 UNION ALL SELECT 3, 0.025 UNION ALL SELECT 4, 0.025
      UNION ALL SELECT 5, 0.03 / 0.57 UNION ALL SELECT 6, 0.03 / 0.57) x ON x.tier = g.tier
JOIN (SELECT tier, SUM(IF(material_Id = 60, probability, 0)) gold, SUM(IF(material_Id = 63, probability, 0)) silver
      FROM treasure_material_groups WHERE material_Group = 56 GROUP BY tier) gs ON gs.tier = g.tier
WHERE g.material_Group = 56;

INSERT INTO treasure_material_groups (material_Group, tier, probability, material_Id) VALUES
    (1056, 1, 0.01, 69), (1056, 2, 0.01, 69), (1056, 3, 0.025, 69), (1056, 4, 0.025, 69),
    (1056, 5, 0.03 / 0.57, 69), (1056, 6, 0.03 / 0.57, 69);
