-- Project ACX: the Facility Hub gets a portal for every weekly Olthoi pincer and Tusker tusk it lacked (JJ 2026-12-29: "take the
-- facility hub and add the other olthoi pincer portals as well as the tusker tusk portals for their weekly turn ins", "there is an
-- empty room in there we could put the higher level tusks and pincers in there"). Twelve, like the hub's own: each is a copy of
-- its Tusker Quarters portal (42182) that leads outside, a few steps from the dungeon's own entrance, with that dungeon's own
-- level limit. All twelve stand in the downstairs hall that held only Tumerok Camps: the Olthoi along its north side, the tuskers
-- along its south ("One side should be olthoi and the other tusker"), each by level from the entrance.
-- Drops are the dungeons' own exits, or the ground 6 m from the entrance (havencells groundz). Weenies 903600-903612, instances
-- 0x78A02F00-0C, without 903601 / ..01: no Brood Matron (JJ: "Brood matron should not be with them"). Re-runnable.
-- Live without a restart: clearcache, acxreloadlandblock 8A02.

DELETE FROM landblock_instance WHERE guid BETWEEN 0x78A02F00 AND 0x78A02F0C;
DELETE FROM weenie WHERE class_Id BETWEEN 903600 AND 903612;

-- Lair of the Eviscerators: Eviscerator Pincer, level 50+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903600, 'acx-hub-lair-of-the-eviscerators', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903600, type, IF(type = 86, 50, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903600, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903600, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903600, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903600, 1, 'Lair of the Eviscerators'), (903600, 16, 'A portal leading to the Marae Lassel Plateau near the Lair of the Eviscerators where the Eviscerator Pincer may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903600, 2, 0x1FC2002D, 134.3, 104.9, 82.005, 1.0, 0, 0, -0.0);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F00, 903600, 0x8A02010F, 52, -7.5, -12.1, 0.076251, 0, 0, -0.997089, 0, NOW());

-- Olthoi Warrior Nest: Warrior Pincer, level 70+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903602, 'acx-hub-olthoi-warrior-nest', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903602, type, IF(type = 86, 70, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903602, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903602, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903602, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903602, 1, 'Olthoi Warrior Nest'), (903602, 16, 'A portal leading to the Marae Lassel Plateau near the Olthoi Warrior Nest where the Warrior Pincer may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903602, 2, 0x19BA003A, 184.8, 30, 131.1, 0.588003, 0, 0, 0.808859);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F02, 903602, 0x8A020114, 56.3, -7.5, -12.1, 0.053614, 0, 0, -0.998562, 0, NOW());

-- Mutilator Tunnels: Mutilator Pincer, level 80+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903603, 'acx-hub-mutilator-tunnels', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903603, type, IF(type = 86, 80, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903603, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903603, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903603, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903603, 1, 'Mutilator Tunnels'), (903603, 16, 'A portal leading to the Marae Lassel Plateau near the Mutilator Tunnels where the Mutilator Pincer may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903603, 2, 0x1DC10035, 152, 98, 74.7, 0.010868, 0, 0, -0.999941);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F03, 903603, 0x8A020114, 60.6, -7.5, -12.1, 0.0, 0, 0, -1.0, 0, NOW());

-- Hive Eviscerator Burrow: Hive Eviscerator Pincer, level 200+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903604, 'acx-hub-hive-eviscerator-burrow', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903604, type, IF(type = 86, 200, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903604, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903604, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903604, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903604, 1, 'Hive Eviscerator Burrow'), (903604, 16, 'A portal leading to the Marae Lassel Plateau near the Hive Eviscerator Burrow where the Hive Eviscerator Pincer may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903604, 2, 0x23BC0022, 97.67, 43.59, 143.277, 0.153437, 0, 0, 0.988158);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F04, 903604, 0x8A020114, 64.9, -8.2, -12.1, 0.229753, 0, 0, 0.973249, 0, NOW());

-- Hive Warrior Mound: Hive Warrior Pincer, level 200+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903605, 'acx-hub-hive-warrior-mound', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903605, type, IF(type = 86, 200, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903605, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903605, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903605, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903605, 1, 'Hive Warrior Mound'), (903605, 16, 'A portal leading to the Marae Lassel Plateau near the Hive Warrior Mound where the Hive Warrior Pincer may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903605, 2, 0x19BC0038, 164.21, 169.78, 138.791, 0.060739, 0, 0, 0.998154);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F05, 903605, 0x8A020116, 69, -12.3, -12.1, 0.629341, 0, 0, 0.777129, 0, NOW());

-- Tusker Den: Snow Tusker Leader Tusk, level 200+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903606, 'acx-hub-tusker-den', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903606, type, IF(type = 86, 200, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903606, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903606, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903606, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903606, 1, 'Tusker Den'), (903606, 16, 'A portal leading to the Tusker Den where the Snow Tusker Leader Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903606, 2, 0x77E8001F, 92.84, 146.46, 125.748, 0.984841, 0, 0, 0.17346);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F06, 903606, 0x8A020117, 69.9, -16.5, -12.1, 0.797004, 0, 0, 0.603973, 0, NOW());

-- Tusker Lacuna: Devastator Tusk, level 100+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903607, 'acx-hub-tusker-lacuna', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903607, type, IF(type = 86, 100, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903607, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903607, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903607, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903607, 1, 'Tusker Lacuna'), (903607, 16, 'A portal leading to Aphus Lassel near the Tusker Lacuna where the Devastator Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903607, 2, 0xF0730031, 156.05, 12.52, 32.057, 0.706228, 0, 0, -0.707985);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F07, 903607, 0x8A020117, 67.2, -19.2, -12.1, 0.92388, 0, 0, 0.382683, 0, NOW());

-- Tusker Honeycombs: Assailer Tusk, level 80+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903608, 'acx-hub-tusker-honeycombs', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903608, type, IF(type = 86, 80, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903608, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903608, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903608, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903608, 1, 'Tusker Honeycombs'), (903608, 16, 'A portal leading to Aphus Lassel near the Tusker Honeycombs where the Assailer Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903608, 2, 0xEC7D0008, 21.25, 168.25, 12.005, 0.771062, 0, 0, 0.63676);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F08, 903608, 0x8A020115, 64.5, -21.9, -12.1, 0.988281, 0, 0, 0.152643, 0, NOW());

-- Tusker Tunnels: Plated Tusker Tusk, level 70+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903609, 'acx-hub-tusker-tunnels', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903609, type, IF(type = 86, 70, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903609, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903609, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903609, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903609, 1, 'Tusker Tunnels'), (903609, 16, 'A portal leading to Aphus Lassel near the Tusker Tunnels where the Plated Tusker Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903609, 2, 0xEB7F0017, 68.83, 147.82, 13.692, 0.922631, 0, 0, -0.385683);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F09, 903609, 0x8A020115, 55.5, -21.9, -12.1, 0.988281, 0, 0, -0.152643, 0, NOW());

-- Tusker Holding: Rampager Tusk, level 60+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903610, 'acx-hub-tusker-holding', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903610, type, IF(type = 86, 60, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903610, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903610, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903610, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903610, 1, 'Tusker Holding'), (903610, 16, 'A portal leading to Aphus Lassel near the Tusker Holding where the Rampager Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903610, 2, 0xEA7B0001, 9.45, 23.53, 54.049, 0.379744, 0, 0, -0.925092);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F0A, 903610, 0x8A020110, 52.97, -19.4, -12.1, 0.960784, 0, 0, -0.277299, 0, NOW());

-- Tusker Armory: Armored Tusker Tusk, level 50+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903611, 'acx-hub-tusker-armory', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903611, type, IF(type = 86, 50, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903611, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903611, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903611, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903611, 1, 'Tusker Armory'), (903611, 16, 'A portal leading to Aphus Lassel near the Tusker Armory where the Armored Tusker Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903611, 2, 0xEF7F000C, 31.9, 86.2, 12.005, 1.0, 0, 0, -0.0);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F0B, 903611, 0x8A020110, 50.43, -16.8, -12.1, 0.928506, 0, 0, -0.371318, 0, NOW());

-- Tusker Pits: Silver Tusker Tusk, level 45+
INSERT INTO weenie (class_Id, class_Name, type, last_Modified) VALUES (903612, 'acx-hub-tusker-pits', 7, NOW());
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 903612, type, IF(type = 86, 45, value) FROM weenie_properties_int WHERE object_Id = 42182;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 903612, type, value FROM weenie_properties_bool WHERE object_Id = 42182;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 903612, type, value FROM weenie_properties_float WHERE object_Id = 42182;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 903612, type, value FROM weenie_properties_d_i_d WHERE object_Id = 42182;
INSERT INTO weenie_properties_string (object_Id, type, value) VALUES (903612, 1, 'Tusker Pits'), (903612, 16, 'A portal leading to Aphus Lassel near the Tusker Pits where the Silver Tusker Tusk may be found.');
INSERT INTO weenie_properties_position (object_Id, position_Type, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z)
VALUES (903612, 2, 0xF2800010, 24.7, 174.7, 12.005, 0.883311, 0, 0, -0.468787);
INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child, last_Modified)
VALUES (0x78A02F0C, 903612, 0x8A02010F, 47.9, -14.3, -12.1, 0.859016, 0, 0, -0.511948, 0, NOW());
