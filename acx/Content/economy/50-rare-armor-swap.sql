-- Project ACX: the rare armor swap (JJ 2026-12-02: "add the rare armor too", "limit a weapon trade in for only a
-- weapon and a armor for only a piece of armor", "put it in concordia by the weapon trader").
-- Same as the rare weapon swap (30-rare-weapon-swap.sql), with its own coin so the two never mix (a vendor takes one
-- currency, PropertyDataId.AlternateCurrency):
--   the Emissary of Asheron (45492) takes any of the 47 tier-4 rares (32 armor, 15 jewelry; all Value 50,000) for a
--   Rare Armor Coin (900945, a copy of the Rare Coin that glows blue instead of purple);
--   the Rare Armor Vendor (900946, a copy of the Rare Weapon Vendor 45485) sells all 47 for 1 Rare Armor Coin each
--   (SellPrice 0.00002 x 50,000 = 1), and stands beside the weapon vendor in Concordia (80-placements.sql).
-- Run after 30-rare-weapon-swap.sql. Re-runnable. Restart the server after applying (new weenies).

DROP TEMPORARY TABLE IF EXISTS acx_rare_armor;
CREATE TEMPORARY TABLE acx_rare_armor (wcid INT UNSIGNED PRIMARY KEY);
INSERT INTO acx_rare_armor (wcid) VALUES (30352),(30353),(30354),(30355),(30356),(30357),(30358),(30359),(30360),(30361),(30362),(30363),(30364),(30365),(30366),(30367),(30368),(30369),(30370),(30371),(30372),(30373),(30510),(30511),(30512),(30513),(30514),(30515),(30516),(30517),(30518),(30519),(30520),(30521),(30522),(30523),(30524),(30525),(30526),(30527),(30528),(30529),(30530),(30531),(30532),(30533),(30534);

-- ===== the coin: a copy of the Rare Coin (45493) =====
DELETE FROM weenie WHERE class_Id = 900945;   -- property rows go with it (ON DELETE CASCADE)
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) SELECT 900945, 'acx-rare-armor-coin', type, NOW() FROM weenie WHERE class_Id = 45493;
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 900945, type, value FROM weenie_properties_int WHERE object_Id = 45493 AND type <> 18;
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (900945, 18, 128);   -- UiEffects: Frost (blue); the weapon coin is purple
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 900945, type, value FROM weenie_properties_bool WHERE object_Id = 45493;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 900945, type, value FROM weenie_properties_d_i_d WHERE object_Id = 45493;
INSERT INTO weenie_properties_string (object_Id, type, value) SELECT 900945, type, value FROM weenie_properties_string WHERE object_Id = 45493 AND type NOT IN (1, 16, 20);
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES
    (900945,  1, 'Rare Armor Coin'),
    (900945, 16, 'Buys one rare piece of armor or jewelry from the Rare Armor Vendor.'),
    (900945, 20, 'Rare Armor Coins');

-- ===== the vendor: a copy of the Rare Weapon Vendor (45485) =====
DELETE FROM weenie WHERE class_Id = 900946;
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) SELECT 900946, 'acx-rare-armor-vendor', type, NOW() FROM weenie WHERE class_Id = 45485;
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 900946, type, value FROM weenie_properties_int WHERE object_Id = 45485;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 900946, type, value FROM weenie_properties_bool WHERE object_Id = 45485;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 900946, type, value FROM weenie_properties_float WHERE object_Id = 45485;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 900946, type, IF(type = 57, 900945, value) FROM weenie_properties_d_i_d WHERE object_Id = 45485;   -- 57 AlternateCurrency
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (900946, 1, 'Rare Armor Vendor');
INSERT INTO weenie_properties_attribute (object_Id, type, init_Level, level_From_C_P, c_P_Spent)
    SELECT 900946, type, init_Level, level_From_C_P, c_P_Spent FROM weenie_properties_attribute WHERE object_Id = 45485;
INSERT INTO weenie_properties_attribute_2nd (object_Id, type, init_Level, level_From_C_P, c_P_Spent, current_Level)
    SELECT 900946, type, init_Level, level_From_C_P, c_P_Spent, current_Level FROM weenie_properties_attribute_2nd WHERE object_Id = 45485;
INSERT INTO weenie_properties_body_part (object_Id, `key`, d_Type, d_Val, d_Var, base_Armor, armor_Vs_Slash, armor_Vs_Pierce, armor_Vs_Bludgeon, armor_Vs_Cold, armor_Vs_Fire, armor_Vs_Acid, armor_Vs_Electric, armor_Vs_Nether, b_h, h_l_f, m_l_f, l_l_f, h_r_f, m_r_f, l_r_f, h_l_b, m_l_b, l_l_b, h_r_b, m_r_b, l_r_b)
    SELECT 900946, `key`, d_Type, d_Val, d_Var, base_Armor, armor_Vs_Slash, armor_Vs_Pierce, armor_Vs_Bludgeon, armor_Vs_Cold, armor_Vs_Fire, armor_Vs_Acid, armor_Vs_Electric, armor_Vs_Nether, b_h, h_l_f, m_l_f, l_l_f, h_r_f, m_r_f, l_r_f, h_l_b, m_l_b, l_l_b, h_r_b, m_r_b, l_r_b
    FROM weenie_properties_body_part WHERE object_Id = 45485;
-- its vendor chatter (one emote)
INSERT INTO weenie_properties_emote (object_Id, category, probability, weenie_Class_Id, style, substyle, quest, vendor_Type, min_Health, max_Health)
    SELECT 900946, category, probability, weenie_Class_Id, style, substyle, quest, vendor_Type, min_Health, max_Health FROM weenie_properties_emote WHERE object_Id = 45485 ORDER BY id LIMIT 1;
SET @e = LAST_INSERT_ID();
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, motion, message, test_String, min, max, min_64, max_64, min_Dbl, max_Dbl, stat, display, amount, amount_64, hero_X_P_64, percent, spell_Id, wealth_Rating, treasure_Class, treasure_Type, p_Script, sound, destination_Type, weenie_Class_Id, stack_Size, palette, shade, try_To_Bond, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
    SELECT @e, `order`, type, delay, extent, motion, message, test_String, min, max, min_64, max_64, min_Dbl, max_Dbl, stat, display, amount, amount_64, hero_X_P_64, percent, spell_Id, wealth_Rating, treasure_Class, treasure_Type, p_Script, sound, destination_Type, weenie_Class_Id, stack_Size, palette, shade, try_To_Bond, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z
    FROM weenie_properties_emote_action WHERE emote_Id = (SELECT id FROM weenie_properties_emote WHERE object_Id = 45485 ORDER BY id LIMIT 1);
-- the shop: every rare armor and jewelry piece
INSERT INTO weenie_properties_create_list (object_Id, destination_Type, weenie_Class_Id, stack_Size, palette, shade, try_To_Bond)
    SELECT 900946, 4, wcid, -1, 0, 0, 0 FROM acx_rare_armor;

-- ===== the Emissary: a Give emote per rare armor piece, going to his ArmorCoin emote =====
DELETE a FROM weenie_properties_emote_action a JOIN weenie_properties_emote e ON e.id = a.emote_Id
    WHERE e.object_Id = 45492 AND ((e.category = 6 AND e.weenie_Class_Id IN (SELECT wcid FROM acx_rare_armor)) OR (e.category = 32 AND e.quest = 'ArmorCoin'));
DELETE FROM weenie_properties_emote
    WHERE object_Id = 45492 AND ((category = 6 AND weenie_Class_Id IN (SELECT wcid FROM acx_rare_armor)) OR (category = 32 AND quest = 'ArmorCoin'));
INSERT INTO weenie_properties_emote (object_Id, category, probability, weenie_Class_Id) SELECT 45492, 6, 1, wcid FROM acx_rare_armor;
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message)
    SELECT e.id, 0, 67, 0, 1, 'ArmorCoin' FROM weenie_properties_emote e JOIN acx_rare_armor r ON r.wcid = e.weenie_Class_Id
    WHERE e.object_Id = 45492 AND e.category = 6;
INSERT INTO weenie_properties_emote (object_Id, category, probability, quest) VALUES (45492, 32, 1, 'ArmorCoin');
SET @c = LAST_INSERT_ID();
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message, weenie_Class_Id, stack_Size) VALUES
    (@c, 0, 10, 0, 1, 'May your new armor suit you well.', NULL, NULL),
    (@c, 1, 3, 0, 1, NULL, 900945, 1);
-- his greeting names both swaps
UPDATE weenie_properties_emote_action a JOIN weenie_properties_emote e ON e.id = a.emote_Id
    SET a.message = 'I am collecting the rare weapons, armor and jewelry that adventurers stumble upon from time to time.'
    WHERE e.object_Id = 45492 AND e.category = 7 AND a.`order` = 1;
UPDATE weenie_properties_emote_action a JOIN weenie_properties_emote e ON e.id = a.emote_Id
    SET a.message = 'Give me a weapon for a Rare Coin, or armor or jewelry for a Rare Armor Coin, and buy a new one of the same kind.'
    WHERE e.object_Id = 45492 AND e.category = 7 AND a.`order` = 2;

DROP TEMPORARY TABLE acx_rare_armor;
