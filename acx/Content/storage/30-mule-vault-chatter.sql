-- Project ACX: idle chatter for the Mule Master (900903) and the Vault Keeper (900707), who don't think much of each other
-- (2026-12-10). Said aloud, heard within 20 m. Creatures get a chance to speak every 5 seconds: ten lines at 0.25% each is
-- about one line every three minutes. Runs after 10-haven-vaults.sql and 20-mule-master.sql, which make the two anew.
-- Re-runnable. Restart the server after applying.
DELETE FROM weenie_properties_emote WHERE object_Id IN (900903, 900707) AND category = 5;

-- Mule Master
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0025);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'The Vault Keeper rents you a box. I''ll give you a whole person, free.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0050);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Over there they call it secure storage. I call it a chest with a landlord.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0075);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Level 275, and he still can''t swing a stick. Beautiful, isn''t it?');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0100);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'You''re not a hoarder. You''re a collector who ran out of shelf.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0125);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'You''ll sort those bags tomorrow. Sure you will.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0150);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Nobody ever outgrows a mule. They just come back for another.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0175);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'You kept six of those? In case five get lonely?');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0200);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'No, the mules don''t get a say. That''s what makes them mules.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0225);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'See that acid pit? Best friend you''ve got. You should visit more.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900903, 5, 0.0250);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'I asked my last mule what he was thinking about. He''s still working on it.');

-- Vault Keeper
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0025);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'That fellow over there turns people into luggage. I just sell chests.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0050);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'In all my years, not one vault has asked me to feed it.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0075);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Miss your rent and somebody gets a lovely surprise.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0100);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'So which mule has your good sword? Take your time. My chests aren''t going anywhere.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0125);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'A mule never forgets what you gave it. You''ll forget which mule.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0150);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'He says mules are free. Ask the mule how free it feels.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0175);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Lost your key? Happens to everyone. Mostly you, though.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0200);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'I''d never judge what you keep in there. Not out loud.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0225);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Thirty days'' rent, and not one hoofprint on your silk.');
INSERT INTO weenie_properties_emote (object_Id, category, probability) VALUES (900707, 5, 0.0250);
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message) VALUES (LAST_INSERT_ID(), 0, 8, 0, 20, 'Yes, it''s full. No, staring at it doesn''t help.');
