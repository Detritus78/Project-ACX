-- Project ACX (JJ 2027-01-02): Onyx imbues a weapon that deals nether damage with Nether Rending. Nether weapons had no
-- rend (the best imbue they could take was Armor Rending) and trailed the right rended elemental weapon by about 30% at
-- JJ's hunting spots (/acxclasses); with the rend and acx_nether_weapon_share they are about 12% behind (melee) to 20%
-- (thrown): one weapon for everything, a little behind the right one.
-- Recipe 9318 is Red Garnet's (4452: Weapon Tinkering, an imbue: one per item, with the imbue icon underlay) with the ACX
-- effect 0x3800100E (Managers/RecipeManager_Acx.cs: AcxTinker.NetherRend). The code offers it on melee and missile weapons,
-- never on a caster, and a bomb takes no imbue; the extra requirement refuses a weapon that doesn't deal nether damage.
-- The Onyx bag's use text and target types are 30-salvage-remap.sql's, its colour 40-salvage-bag-colors.sql's, its drop
-- rate 60-acx-gem-salvage-rates.sql's. Bags already in the world: acx/shard-migrations/2027-01-02-onyx-bags-usable.sql.
-- Re-runnable.

DELETE FROM recipe WHERE id = 9318;   -- its mods and requirements go with it (ON DELETE CASCADE)

INSERT INTO recipe (id, unknown_1, skill, difficulty, salvage_Type, success_W_C_I_D, success_Amount, success_Message,
    fail_W_C_I_D, fail_Amount, fail_Message,
    success_Destroy_Source_Chance, success_Destroy_Source_Amount, success_Destroy_Source_Message,
    success_Destroy_Target_Chance, success_Destroy_Target_Amount, success_Destroy_Target_Message,
    fail_Destroy_Source_Chance, fail_Destroy_Source_Amount, fail_Destroy_Source_Message,
    fail_Destroy_Target_Chance, fail_Destroy_Target_Amount, fail_Destroy_Target_Message,
    data_Id, last_Modified)
SELECT 9318, t.unknown_1, t.skill, t.difficulty, t.salvage_Type, 0, 0, 'You apply the onyx, imbuing the weapon with Nether Rending.',
    0, 0, 'You apply the onyx, but in the process you destroy the target.',
    t.success_Destroy_Source_Chance, t.success_Destroy_Source_Amount, t.success_Destroy_Source_Message,
    t.success_Destroy_Target_Chance, t.success_Destroy_Target_Amount, t.success_Destroy_Target_Message,
    t.fail_Destroy_Source_Chance, t.fail_Destroy_Source_Amount, t.fail_Destroy_Source_Message,
    t.fail_Destroy_Target_Chance, t.fail_Destroy_Target_Amount, t.fail_Destroy_Target_Message,
    t.data_Id, NOW()
FROM recipe t WHERE t.id = 4452;

INSERT INTO recipe_mod (recipe_Id, executes_On_Success, health, stamina, mana, unknown_7, data_Id, unknown_9, instance_Id)
-- 939528206 = 0x3800100E (a hex literal in IF() is a byte string to MySQL)
SELECT 9318, m.executes_On_Success, m.health, m.stamina, m.mana, m.unknown_7, IF(m.data_Id <> 0, 939528206, 0), m.unknown_9, m.instance_Id
FROM recipe_mod m WHERE m.recipe_Id = 4452 ORDER BY m.id;

INSERT INTO recipe_mods_string (recipe_Mod_Id, `index`, stat, value, enum, source)
SELECT n.id, s.`index`, s.stat, s.value, s.enum, s.source
FROM recipe_mod n JOIN recipe_mod m ON m.recipe_Id = 4452 AND (m.data_Id <> 0) = (n.data_Id <> 0)
JOIN recipe_mods_string s ON s.recipe_Mod_Id = m.id
WHERE n.recipe_Id = 9318;

INSERT INTO recipe_mods_d_i_d (recipe_Mod_Id, `index`, stat, value, enum, source)
SELECT n.id, d.`index`, d.stat, d.value, d.enum, d.source
FROM recipe_mod n JOIN recipe_mod m ON m.recipe_Id = 4452 AND (m.data_Id <> 0) = (n.data_Id <> 0)
JOIN recipe_mods_d_i_d d ON d.recipe_Mod_Id = m.id
WHERE n.recipe_Id = 9318;

-- the template's requirements (workmanship, under 10 tinks, not imbued already, a full bag), and a weapon that deals nether
INSERT INTO recipe_requirements_int (recipe_Id, `index`, stat, value, enum, message)
SELECT 9318, r.`index`, r.stat, r.value, r.enum, r.message FROM recipe_requirements_int r WHERE r.recipe_Id = 4452;

INSERT INTO recipe_requirements_int (recipe_Id, `index`, stat, value, enum, message)
VALUES (9318, 0, 45, 1024, 5, 'Onyx only takes on a weapon that deals nether damage!');   -- DamageType NotEqualNotExist Nether
