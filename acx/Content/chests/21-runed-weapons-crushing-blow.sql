-- Project ACX (2026-12-27): the Runed weapons get Crushing Blow back, smaller (JJ: "I kinda feel like I was to harsh on the runed
-- weapons now", "3x on the singles, 2x on the Poniard"). 20-runed-weapons-no-crits.sql (12-24) took off Biting Strike 0.2 and
-- Crushing Blow 4; on the dummy bench (/acxgear <wcid> 120 wield=325 proc=1 single=1 dummy=1, Gossamer Flesh rolled per strike,
-- Major transfers, loot rended + one extra + fully tinked) that left them 23-26% slower than like-for-like loot. Crushing Blow 3x
-- on the one-strike kinds: Partizan -7%, Flamberge -6%, Knuckles -4%; the Poniards strike three times, so 2x: +4%.
-- Bows, crossbows, atlatls and the Two Handed Corsesca can't be benched; they take 3x like the other one-strike kinds.
-- The Slashing Batons (casters) are left out as before. Runs after 20 (which deletes 136/147). Owned copies:
-- shard-migrations/2026-12-27-runed-weapons-crushing-blow.sql. Re-runnable.
DELETE FROM weenie_properties_float WHERE type = 136 AND object_Id IN
    (32974, 32975, 32976, 32977, 32979, 32980, 32981, 32982, 32983, 32985, 41084,
     33203, 33204, 33205, 33207, 33208, 33209, 33210, 33211, 33212, 33213, 41085);
INSERT INTO weenie_properties_float (object_Id, type, value) VALUES
    (32974, 136, 3), (32975, 136, 3), (32976, 136, 3), (32977, 136, 3), (32979, 136, 3), (32980, 136, 3),    -- Princely Runed
    (32981, 136, 3), (32982, 136, 3), (32983, 136, 3), (41084, 136, 3), (32985, 136, 2),                     -- ... Poniard 2x
    (33203, 136, 3), (33204, 136, 3), (33205, 136, 3), (33207, 136, 3), (33209, 136, 3), (33210, 136, 3),    -- Royal Runed
    (33211, 136, 3), (33212, 136, 3), (33213, 136, 3), (41085, 136, 3), (33208, 136, 2);                     -- ... Poniard 2x
