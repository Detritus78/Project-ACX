-- Project ACX (2026-12-04): the Aerlinthe volcano chain can be run by one player (JJ: "find a way to simplify it for less
-- people. Or even one person"). Retail's chain: Sluice Gate Bar to the Repair Golem (SluiceGolemGen off, ForgeGolemGen
-- on) -> Pyreal Forge Bellows to the Smithing Golem (the Tenkarrdun eruption, the Behemoth's MegaMagmaGen) -> the
-- Behemoth (10 Black Boulders) -> the Tenkarrdun Hellfire -> the port eruption -> the Relic Watchman, whose death
-- brings the Repair Golem back (SluiceGolemGen). A player who took the boulders and left jammed the chain for everyone
-- until a restart. Now the Behemoth's death also brings the Repair Golem back; the eruptions after it (Hellfire, port,
-- Esper, Lethe) stay as they were, for whoever wants them. Re-runnable.
DELETE a FROM weenie_properties_emote_action a JOIN weenie_properties_emote e ON e.id = a.emote_Id
WHERE e.object_Id = 7392 AND e.category = 3 AND a.type = 23 AND a.message = 'SluiceGolemGen';
INSERT INTO weenie_properties_emote_action (emote_Id, `order`, type, delay, extent, message)
SELECT e.id, (SELECT MAX(a2.`order`) + 1 FROM weenie_properties_emote_action a2 WHERE a2.emote_Id = e.id), 23, 0, 1, 'SluiceGolemGen'
FROM weenie_properties_emote e WHERE e.object_Id = 7392 AND e.category = 3;

-- the Repair Golem's spawner (Sluice Golem Gen) waited 6000 s (100 minutes) after its event came on, and the wait starts
-- over whenever the Lower Reservoir unloads, so a solo player could stand there for 100 minutes. 5 minutes now; the
-- weekly limit on each hand-in still stops farming (JJ 2026-12-04: "oh yes"). The other spawners wait 30-240 s.
DELETE FROM weenie_properties_float WHERE object_Id = 7368 AND type = 121;   -- GeneratorInitialDelay
INSERT INTO weenie_properties_float (object_Id, type, value) VALUES (7368, 121, 300);
