-- Project ACX (2026-11-28): the salvages ACX gave jobs (30-salvage-remap.sql) mostly come from the shared Gem material
-- group (9), and at T5-6 retail gave that group almost wholly to the costly gems: Green Jade, Amethyst, Yellow Garnet,
-- Tourmaline, White Jade about 1 item in 3,000 at T6, White Quartz, Onyx, Turquoise, Tiger Eye about 1 in 10,000, and
-- Serpentine (a Stone) never on gear. JJ: raise them to about 0.3% of equipment drops each at T5 and up (T6 rows
-- serve T7-8 too). Gem is ~14.3% of equipment material rolls at T5-6, so each gets 2.1% of the Gem group; Serpentine
-- joins the group; the other gems are scaled down to make room (mostly Ruby, Sapphire, Emerald and the like).
-- Tourmaline and White Jade (no use) keep retail's rates; the rest of the group is scaled to fill.
-- Onyx joined the raised ones on 2027-01-02, when it became the Nether Rending imbue (70-onyx-nether-rending.sql).
-- The retail rows are kept in acx_gem_group_retail on the first run, so this stays re-runnable.
-- The server loads these tables at startup: restart after applying.

CREATE TABLE IF NOT EXISTS acx_gem_group_retail AS
SELECT tier, probability, material_Id FROM treasure_material_groups WHERE material_Group = 9 AND tier IN (5, 6);

DELETE FROM treasure_material_groups WHERE material_Group = 9 AND tier IN (5, 6);

-- 12 Amethyst, 24 Green Jade, 32 Onyx, 42 Tiger Eye, 44 Turquoise, 46 White Quartz, 48 Yellow Garnet (MaterialType): 2.1%
-- each, with Serpentine below (8 in all); 43 Tourmaline, 45 White Jade: retail's
INSERT INTO treasure_material_groups (material_Group, tier, probability, material_Id)
SELECT 9, r.tier,
    CASE WHEN r.material_Id IN (12, 24, 32, 42, 44, 46, 48) THEN 0.021
         WHEN r.material_Id IN (43, 45) THEN r.probability
         ELSE r.probability * (1 - 0.021 * 8 - o.kept) / o.other END,
    r.material_Id
FROM acx_gem_group_retail r
JOIN (SELECT tier,
             SUM(IF(material_Id IN (12, 24, 42, 44, 46, 48, 32, 43, 45), 0, probability)) other,
             SUM(IF(material_Id IN (43, 45), probability, 0)) kept
      FROM acx_gem_group_retail GROUP BY tier) o ON o.tier = r.tier;

-- 71 Serpentine
INSERT INTO treasure_material_groups (material_Group, tier, probability, material_Id) VALUES (9, 5, 0.021, 71), (9, 6, 0.021, 71);
