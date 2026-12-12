-- Project ACX: Martinate Holding (landblock 0x027E, the last stop for the Ultimate Singularity weapons). The Virindi have
-- been experimenting on the Holding's guards, themselves included (JJ 2026-12-12: "the virindi have been experimenting with
-- their guards ... unusually dangerous for their levels"; "they don't want anyone else with a weapon that can kill them
-- easier"). Holding-only copies at their ORIGINAL levels, but: health x2, skills x1.2, the Inquisitor's War Magic 300,
-- damage x1.3, health regen x1.5, XP x1.5, and a line of lore on appraisal. Names unchanged. Loot is unchanged.
-- History: 2026-12-09 they were +50 levels with XP x5 and skills x1.1 (JJ: "I can clear it at level 80"); that made a
-- 50M XP/hr farm with little danger (JJ 2026-12-12), so levels and XP went back and the danger went up instead.
-- Plated and Silver Tuskers also live in eight other dungeons, so those are untouched; the Executor Assistant
-- (the Ultimate weapon hand-in) stays as it was.
--   901201 Plated Tusker (11541, level 100)   901202 Martinate Virindi Inquisitor (28039, level 100)   901203 Silver Tusker (7184, level 80)
-- File name kept from the first version. Re-runnable. Restart the server after applying.
DROP TEMPORARY TABLE IF EXISTS acx_holding;
CREATE TEMPORARY TABLE acx_holding (wcid INT UNSIGNED PRIMARY KEY, src INT UNSIGNED, class_name VARCHAR(100));
INSERT INTO acx_holding VALUES
    (901201, 11541, 'acx-holding-plated-tusker'),
    (901202, 28039, 'acx-holding-martinate-virindi-inquisitor'),
    (901203, 7184, 'acx-holding-silver-tusker');

-- back to the originals first, so a re-run starts clean (the weenie's properties go with it)
UPDATE landblock_instance i JOIN acx_holding h ON h.wcid = i.weenie_Class_Id SET i.weenie_Class_Id = h.src WHERE (i.obj_Cell_Id >> 16) = 0x027E;
DELETE w FROM weenie w JOIN acx_holding h ON h.wcid = w.class_Id;

INSERT INTO weenie (class_Id, class_Name, type, last_Modified)
SELECT h.wcid, h.class_name, w.type, NOW() FROM acx_holding h JOIN weenie w ON w.class_Id = h.src;

INSERT INTO weenie_properties_anim_part (object_Id, `index`,`animation_Id`) SELECT h.wcid, p.`index`,p.`animation_Id` FROM acx_holding h JOIN weenie_properties_anim_part p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_attribute (object_Id, `type`,`init_Level`,`level_From_C_P`,`c_P_Spent`) SELECT h.wcid, p.`type`,p.`init_Level`,p.`level_From_C_P`,p.`c_P_Spent` FROM acx_holding h JOIN weenie_properties_attribute p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_attribute_2nd (object_Id, `type`,`init_Level`,`level_From_C_P`,`c_P_Spent`,`current_Level`) SELECT h.wcid, p.`type`,p.`init_Level`,p.`level_From_C_P`,p.`c_P_Spent`,p.`current_Level` FROM acx_holding h JOIN weenie_properties_attribute_2nd p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_body_part (object_Id, `key`,`d_Type`,`d_Val`,`d_Var`,`base_Armor`,`armor_Vs_Slash`,`armor_Vs_Pierce`,`armor_Vs_Bludgeon`,`armor_Vs_Cold`,`armor_Vs_Fire`,`armor_Vs_Acid`,`armor_Vs_Electric`,`armor_Vs_Nether`,`b_h`,`h_l_f`,`m_l_f`,`l_l_f`,`h_r_f`,`m_r_f`,`l_r_f`,`h_l_b`,`m_l_b`,`l_l_b`,`h_r_b`,`m_r_b`,`l_r_b`) SELECT h.wcid, p.`key`,p.`d_Type`,p.`d_Val`,p.`d_Var`,p.`base_Armor`,p.`armor_Vs_Slash`,p.`armor_Vs_Pierce`,p.`armor_Vs_Bludgeon`,p.`armor_Vs_Cold`,p.`armor_Vs_Fire`,p.`armor_Vs_Acid`,p.`armor_Vs_Electric`,p.`armor_Vs_Nether`,p.`b_h`,p.`h_l_f`,p.`m_l_f`,p.`l_l_f`,p.`h_r_f`,p.`m_r_f`,p.`l_r_f`,p.`h_l_b`,p.`m_l_b`,p.`l_l_b`,p.`h_r_b`,p.`m_r_b`,p.`l_r_b` FROM acx_holding h JOIN weenie_properties_body_part p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_book (object_Id, `max_Num_Pages`,`max_Num_Chars_Per_Page`) SELECT h.wcid, p.`max_Num_Pages`,p.`max_Num_Chars_Per_Page` FROM acx_holding h JOIN weenie_properties_book p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_book_page_data (object_Id, `page_Id`,`author_Id`,`author_Name`,`author_Account`,`ignore_Author`,`page_Text`) SELECT h.wcid, p.`page_Id`,p.`author_Id`,p.`author_Name`,p.`author_Account`,p.`ignore_Author`,p.`page_Text` FROM acx_holding h JOIN weenie_properties_book_page_data p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_bool (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_bool p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_create_list (object_Id, `destination_Type`,`weenie_Class_Id`,`stack_Size`,`palette`,`shade`,`try_To_Bond`) SELECT h.wcid, p.`destination_Type`,p.`weenie_Class_Id`,p.`stack_Size`,p.`palette`,p.`shade`,p.`try_To_Bond` FROM acx_holding h JOIN weenie_properties_create_list p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_d_i_d (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_d_i_d p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_emote (object_Id, `category`,`probability`,`weenie_Class_Id`,`style`,`substyle`,`quest`,`vendor_Type`,`min_Health`,`max_Health`) SELECT h.wcid, p.`category`,p.`probability`,p.`weenie_Class_Id`,p.`style`,p.`substyle`,p.`quest`,p.`vendor_Type`,p.`min_Health`,p.`max_Health` FROM acx_holding h JOIN weenie_properties_emote p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_event_filter (object_Id, `event`) SELECT h.wcid, p.`event` FROM acx_holding h JOIN weenie_properties_event_filter p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_float (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_float p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_generator (object_Id, `probability`,`weenie_Class_Id`,`delay`,`init_Create`,`max_Create`,`when_Create`,`where_Create`,`stack_Size`,`palette_Id`,`shade`,`obj_Cell_Id`,`origin_X`,`origin_Y`,`origin_Z`,`angles_W`,`angles_X`,`angles_Y`,`angles_Z`) SELECT h.wcid, p.`probability`,p.`weenie_Class_Id`,p.`delay`,p.`init_Create`,p.`max_Create`,p.`when_Create`,p.`where_Create`,p.`stack_Size`,p.`palette_Id`,p.`shade`,p.`obj_Cell_Id`,p.`origin_X`,p.`origin_Y`,p.`origin_Z`,p.`angles_W`,p.`angles_X`,p.`angles_Y`,p.`angles_Z` FROM acx_holding h JOIN weenie_properties_generator p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_i_i_d (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_i_i_d p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_int (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_int p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_int64 (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_int64 p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_palette (object_Id, `sub_Palette_Id`,`offset`,`length`) SELECT h.wcid, p.`sub_Palette_Id`,p.`offset`,p.`length` FROM acx_holding h JOIN weenie_properties_palette p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_position (object_Id, `position_Type`,`obj_Cell_Id`,`origin_X`,`origin_Y`,`origin_Z`,`angles_W`,`angles_X`,`angles_Y`,`angles_Z`) SELECT h.wcid, p.`position_Type`,p.`obj_Cell_Id`,p.`origin_X`,p.`origin_Y`,p.`origin_Z`,p.`angles_W`,p.`angles_X`,p.`angles_Y`,p.`angles_Z` FROM acx_holding h JOIN weenie_properties_position p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_skill (object_Id, `type`,`level_From_P_P`,`s_a_c`,`p_p`,`init_Level`,`resistance_At_Last_Check`,`last_Used_Time`) SELECT h.wcid, p.`type`,p.`level_From_P_P`,p.`s_a_c`,p.`p_p`,p.`init_Level`,p.`resistance_At_Last_Check`,p.`last_Used_Time` FROM acx_holding h JOIN weenie_properties_skill p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_spell_book (object_Id, `spell`,`probability`) SELECT h.wcid, p.`spell`,p.`probability` FROM acx_holding h JOIN weenie_properties_spell_book p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_string (object_Id, `type`,`value`) SELECT h.wcid, p.`type`,p.`value` FROM acx_holding h JOIN weenie_properties_string p ON p.object_Id = h.src ORDER BY h.wcid, p.id;
INSERT INTO weenie_properties_texture_map (object_Id, `index`,`old_Id`,`new_Id`) SELECT h.wcid, p.`index`,p.`old_Id`,p.`new_Id` FROM acx_holding h JOIN weenie_properties_texture_map p ON p.object_Id = h.src ORDER BY h.wcid, p.id;

-- emote actions: each copied emote pairs with its original by position (both numbered in id order per monster)
INSERT INTO weenie_properties_emote_action (emote_Id, `order`,`type`,`delay`,`extent`,`motion`,`message`,`test_String`,`min`,`max`,`min_64`,`max_64`,`min_Dbl`,`max_Dbl`,`stat`,`display`,`amount`,`amount_64`,`hero_X_P_64`,`percent`,`spell_Id`,`wealth_Rating`,`treasure_Class`,`treasure_Type`,`p_Script`,`sound`,`destination_Type`,`weenie_Class_Id`,`stack_Size`,`palette`,`shade`,`try_To_Bond`,`obj_Cell_Id`,`origin_X`,`origin_Y`,`origin_Z`,`angles_W`,`angles_X`,`angles_Y`,`angles_Z`)
SELECT n.id, a.`order`,a.`type`,a.`delay`,a.`extent`,a.`motion`,a.`message`,a.`test_String`,a.`min`,a.`max`,a.`min_64`,a.`max_64`,a.`min_Dbl`,a.`max_Dbl`,a.`stat`,a.`display`,a.`amount`,a.`amount_64`,a.`hero_X_P_64`,a.`percent`,a.`spell_Id`,a.`wealth_Rating`,a.`treasure_Class`,a.`treasure_Type`,a.`p_Script`,a.`sound`,a.`destination_Type`,a.`weenie_Class_Id`,a.`stack_Size`,a.`palette`,a.`shade`,a.`try_To_Bond`,a.`obj_Cell_Id`,a.`origin_X`,a.`origin_Y`,a.`origin_Z`,a.`angles_W`,a.`angles_X`,a.`angles_Y`,a.`angles_Z`
FROM acx_holding h
JOIN (SELECT id, object_Id, ROW_NUMBER() OVER (PARTITION BY object_Id ORDER BY id) rn FROM weenie_properties_emote) o ON o.object_Id = h.src
JOIN (SELECT id, object_Id, ROW_NUMBER() OVER (PARTITION BY object_Id ORDER BY id) rn FROM weenie_properties_emote) n ON n.object_Id = h.wcid AND n.rn = o.rn
JOIN weenie_properties_emote_action a ON a.emote_Id = o.id
ORDER BY n.id, a.id;

-- level unchanged; XP x1.5 (XpOverride int 146)
UPDATE weenie_properties_int p JOIN acx_holding h ON h.wcid = p.object_Id SET p.value = ROUND(p.value * 1.5) WHERE p.type = 146;
-- skills x1.2; the Inquisitor's War Magic (skill 34) to 300, so its spells land on high-level characters
UPDATE weenie_properties_skill p JOIN acx_holding h ON h.wcid = p.object_Id SET p.init_Level = ROUND(p.init_Level * 1.2);
UPDATE weenie_properties_skill SET init_Level = 300 WHERE object_Id = 901202 AND type = 34;
-- health regen x1.5 (HealthRate float 3)
UPDATE weenie_properties_float p JOIN acx_holding h ON h.wcid = p.object_Id SET p.value = p.value * 1.5 WHERE p.type = 3;
-- lore on appraisal (LongDesc string 16)
DELETE p FROM weenie_properties_string p JOIN acx_holding h ON h.wcid = p.object_Id WHERE p.type = 16;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES
    (901201, 16, 'A tusker reshaped by the Virindi in the Holding, its hide threaded with the same singularity they guard. It shrugs off wounds no tusker should survive.'),
    (901203, 16, 'A tusker reshaped by the Virindi in the Holding, its hide threaded with the same singularity they guard. It shrugs off wounds no tusker should survive.'),
    (901202, 16, 'A Virindi who turned the Holding''s experiments on itself, to stay stronger than anyone who comes for what it guards.');
-- health x2: a creature's health is its MaxHealth init plus half its Endurance, so the init becomes 2 x init + Endurance / 2
UPDATE weenie_properties_attribute_2nd p JOIN acx_holding h ON h.wcid = p.object_Id
JOIN weenie_properties_attribute e ON e.object_Id = p.object_Id AND e.type = 2
SET p.current_Level = 2 * p.init_Level + FLOOR(e.init_Level / 2), p.init_Level = 2 * p.init_Level + FLOOR(e.init_Level / 2)
WHERE p.type = 1;
-- damage x1.3 (each body part's attack)
UPDATE weenie_properties_body_part p JOIN acx_holding h ON h.wcid = p.object_Id SET p.d_Val = ROUND(p.d_Val * 1.3) WHERE p.d_Val > 0;

-- Martinate Holding's monsters become the copies
UPDATE landblock_instance i JOIN acx_holding h ON h.src = i.weenie_Class_Id SET i.weenie_Class_Id = h.wcid WHERE (i.obj_Cell_Id >> 16) = 0x027E;

DROP TEMPORARY TABLE acx_holding;
