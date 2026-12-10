-- Project ACX: the Mule Master (900903), who turns a new character into a storage-only mule (Managers/AcxMules.cs; 2026-12-10),
-- and its ACX Mule Bags (900867): a 36-slot pack (a regular one's 24 and 12 more) that can't be dropped, traded, sold or put
-- in a chest; a Town Crier or a garbage barrel takes an empty one.
-- The Mule Master is a copy of a retail Farmer (1381), as a plain NPC; placed in Concordia, moved with ACX Foundry.
-- Re-runnable. Restart the server after applying.
DELETE FROM landblock_instance WHERE weenie_Class_Id = 900903;
DELETE FROM weenie WHERE class_Id IN (900867, 900903);

DROP TEMPORARY TABLE IF EXISTS acx_mule_npc;
CREATE TEMPORARY TABLE acx_mule_npc (class_Id INT UNSIGNED PRIMARY KEY, original INT UNSIGNED, class_Name VARCHAR(100), name VARCHAR(100));
INSERT INTO acx_mule_npc VALUES (900903, 1381, 'acx-mule-master', 'Mule Master');

INSERT INTO weenie (class_Id, class_Name, type, last_Modified) SELECT o.class_Id, o.class_Name, 10, NOW() FROM acx_mule_npc o JOIN weenie w ON w.class_Id = o.original;   -- 10 = Creature: a vendor's own use would open its shop
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_int p ON p.object_Id = o.original;
INSERT INTO weenie_properties_int64 (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_int64 p ON p.object_Id = o.original;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_float p ON p.object_Id = o.original;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_bool p ON p.object_Id = o.original;
INSERT INTO weenie_properties_string (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_string p ON p.object_Id = o.original WHERE p.type <> 5;   -- not the retail title
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_d_i_d p ON p.object_Id = o.original;
INSERT INTO weenie_properties_i_i_d (object_Id, type, value) SELECT o.class_Id, p.type, p.value FROM acx_mule_npc o JOIN weenie_properties_i_i_d p ON p.object_Id = o.original;
INSERT INTO weenie_properties_attribute (object_Id, `type`, `init_Level`, `level_From_C_P`, `c_P_Spent`) SELECT o.class_Id, p.`type`, p.`init_Level`, p.`level_From_C_P`, p.`c_P_Spent` FROM acx_mule_npc o JOIN weenie_properties_attribute p ON p.object_Id = o.original;
INSERT INTO weenie_properties_attribute_2nd (object_Id, `type`, `init_Level`, `level_From_C_P`, `c_P_Spent`, `current_Level`) SELECT o.class_Id, p.`type`, p.`init_Level`, p.`level_From_C_P`, p.`c_P_Spent`, p.`current_Level` FROM acx_mule_npc o JOIN weenie_properties_attribute_2nd p ON p.object_Id = o.original;
INSERT INTO weenie_properties_skill (object_Id, `type`, `level_From_P_P`, `s_a_c`, `p_p`, `init_Level`, `resistance_At_Last_Check`, `last_Used_Time`) SELECT o.class_Id, p.`type`, p.`level_From_P_P`, p.`s_a_c`, p.`p_p`, p.`init_Level`, p.`resistance_At_Last_Check`, p.`last_Used_Time` FROM acx_mule_npc o JOIN weenie_properties_skill p ON p.object_Id = o.original;
INSERT INTO weenie_properties_body_part (object_Id, `key`, `d_Type`, `d_Val`, `d_Var`, `base_Armor`, `armor_Vs_Slash`, `armor_Vs_Pierce`, `armor_Vs_Bludgeon`, `armor_Vs_Cold`, `armor_Vs_Fire`, `armor_Vs_Acid`, `armor_Vs_Electric`, `armor_Vs_Nether`, `b_h`, `h_l_f`, `m_l_f`, `l_l_f`, `h_r_f`, `m_r_f`, `l_r_f`, `h_l_b`, `m_l_b`, `l_l_b`, `h_r_b`, `m_r_b`, `l_r_b`)
SELECT o.class_Id, p.`key`, p.`d_Type`, p.`d_Val`, p.`d_Var`, p.`base_Armor`, p.`armor_Vs_Slash`, p.`armor_Vs_Pierce`, p.`armor_Vs_Bludgeon`, p.`armor_Vs_Cold`, p.`armor_Vs_Fire`, p.`armor_Vs_Acid`, p.`armor_Vs_Electric`, p.`armor_Vs_Nether`, p.`b_h`, p.`h_l_f`, p.`m_l_f`, p.`l_l_f`, p.`h_r_f`, p.`m_r_f`, p.`l_r_f`, p.`h_l_b`, p.`m_l_b`, p.`l_l_b`, p.`h_r_b`, p.`m_r_b`, p.`l_r_b` FROM acx_mule_npc o JOIN weenie_properties_body_part p ON p.object_Id = o.original;
-- their clothes and gear only (2 = wielded), none of a vendor's or collector's other lists
INSERT INTO weenie_properties_create_list (object_Id, `destination_Type`, `weenie_Class_Id`, `stack_Size`, `palette`, `shade`, `try_To_Bond`) SELECT o.class_Id, p.`destination_Type`, p.`weenie_Class_Id`, p.`stack_Size`, p.`palette`, p.`shade`, p.`try_To_Bond` FROM acx_mule_npc o JOIN weenie_properties_create_list p ON p.object_Id = o.original WHERE p.destination_Type = 2;

UPDATE weenie_properties_string s JOIN acx_mule_npc o ON s.object_Id = o.class_Id SET s.value = o.name WHERE s.type = 1;
DROP TEMPORARY TABLE acx_mule_npc;

-- where and facing as placed in game (/loc 2026-12-10), beside a garbage barrel
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child) VALUES
    (0x7018B9A5, 900903, 0x018A0273, 121.587822, -75.980675, 0.005, -0.034893, 0, 0, -0.999391, 0);

-- the mule's bag: the retail backpack in green
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) SELECT 900867, 'acx-mule-bag', type, NOW() FROM weenie WHERE class_Id = 900711;
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 900867, type, value FROM weenie_properties_int WHERE object_Id = 900711 AND type NOT IN (3, 6, 18, 19, 33, 114);
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (900867, 3, 8), (900867, 6, 36), (900867, 19, 0), (900867, 33, 1), (900867, 114, 1);   -- PaletteTemplate (green), ItemsCapacity, Value, Bonded, Attuned
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 900867, type, value FROM weenie_properties_float WHERE object_Id = 900711;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 900867, type, value FROM weenie_properties_bool WHERE object_Id = 900711 AND type <> 69;
INSERT INTO weenie_properties_bool (object_Id, type, value) VALUES (900867, 69, 0);   -- IsSellable
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 900867, type, value FROM weenie_properties_d_i_d WHERE object_Id = 900711 AND type NOT IN (7, 8, 52);
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) VALUES (900867, 7, 268435867), (900867, 8, 100670386);   -- ClothingBase, Icon
INSERT INTO weenie_properties_string (object_Id, type, value) SELECT 900867, type, value FROM weenie_properties_string WHERE object_Id = 900711 AND type NOT IN (1, 16);
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES
    (900867, 1, 'ACX Mule Bag'), (900867, 16, 'Room for 36 items. It stays with the mule, but a Town Crier or a garbage barrel will take it when it''s empty.');
