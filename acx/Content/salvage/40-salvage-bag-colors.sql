-- Project ACX: a salvage bag's colour (PaletteTemplate, PropertyInt 3) says which tinkering skill uses it, as in retail:
--   14 red = Weapon Tinkering, 13 blue = Armor Tinkering, 8 yellow = Item Tinkering, 2 purple = Magic Item Tinkering,
--   4 grey = no tinkering use.
-- The salvage ACX gave a job (30-salvage-remap.sql, 10-silk-and-protections-on-underclothes.sql) still had its retail
-- colour (JJ 2026-11-27: "Can make sure we have the right bag colors on the new salvages?"):
--   Yellow Garnet, White Quartz, Green Jade, Amethyst (element; Weapon, or Magic Item on casters), Teak, Ebony (melee
--   defense bonuses), Obsidian (bomb Potency), Onyx (Nether Rending imbue, 2027-01-02): Weapon, red
--   Tourmaline, White Jade (no use): grey
--   Turquoise, Serpentine (Arcane Lore requirement): Item, yellow
--   Tiger Eye (Elemental Rending imbue): Magic Item, purple
--   Silk (armor on underclothes): Armor, blue
-- Bags already in the world: acx/shard-migrations/2026-11-27-salvage-bag-colors.sql. Re-runnable.

UPDATE weenie_properties_int p JOIN weenie_properties_string n ON n.object_Id = p.object_Id AND n.type = 1
SET p.value = CASE n.value
    WHEN 'Salvaged Yellow Garnet' THEN 14 WHEN 'Salvaged White Quartz' THEN 14 WHEN 'Salvaged Green Jade' THEN 14
    WHEN 'Salvaged Amethyst' THEN 14 WHEN 'Salvaged Onyx' THEN 14 WHEN 'Salvaged Tourmaline' THEN 4
    WHEN 'Salvaged White Jade' THEN 4 WHEN 'Salvaged Teak' THEN 14 WHEN 'Salvaged Ebony' THEN 14 WHEN 'Salvaged Obsidian' THEN 14
    WHEN 'Salvaged Turquoise' THEN 8 WHEN 'Salvaged Serpentine' THEN 8
    WHEN 'Salvaged Tiger Eye' THEN 2
    WHEN 'Salvaged Silk' THEN 13
    ELSE p.value END
WHERE p.type = 3 AND n.value IN ('Salvaged Yellow Garnet', 'Salvaged White Quartz', 'Salvaged Green Jade', 'Salvaged Amethyst',
    'Salvaged Onyx', 'Salvaged Tourmaline', 'Salvaged White Jade', 'Salvaged Teak', 'Salvaged Ebony', 'Salvaged Obsidian', 'Salvaged Turquoise',
    'Salvaged Serpentine', 'Salvaged Tiger Eye', 'Salvaged Silk')
    AND EXISTS (SELECT 1 FROM weenie_properties_d_i_d c WHERE c.object_Id = p.object_Id AND c.type = 7 AND c.value = 0x100003CE);
