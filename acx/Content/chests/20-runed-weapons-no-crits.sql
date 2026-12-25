-- Project ACX (2026-12-24): the Runed weapons (Princely and Royal, from Sturdy Steel chests) lose their built-in Biting
-- Strike (CriticalFrequency 0.2) and Crushing Blow (CriticalMultiplier 4). With their Gossamer Flesh on hit, one imbue and
-- two transfers they killed in under half the time of the best fully tinked loot at their level (/acxgear 33210 120
-- wield=325 proc=1: 3.3 s against 8.8 s); without the two crits, 7.1 s with the curse up and 14.6 s without (loot 14.0 s):
-- about level with tinked loot until Gossamer Flesh lands (JJ: "yup do it. I am glad we caught that"). They keep the curse.
-- The two Runed Slashing Batons (casters: 20% spell crits, no curse) are left as they are for now.
-- Weapons players already own: shard-migrations/2026-12-24-runed-weapons-no-crits.sql. Re-runnable.
DELETE FROM weenie_properties_float WHERE type IN (136, 147) AND object_Id IN
    (32974, 32975, 32976, 32977, 32979, 32980, 32981, 32982, 32983, 32985, 41084,     -- Princely Runed (not the Slashing Baton, 32984)
     33203, 33204, 33205, 33207, 33208, 33209, 33210, 33211, 33212, 33213, 41085);    -- Royal Runed (not the Slashing Baton, 33206)
