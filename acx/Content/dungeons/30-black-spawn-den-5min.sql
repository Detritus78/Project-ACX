-- Project ACX (2026-11-28): Black Spawn Den (Fort Tethana's, landblock 0105) respawns in 5 minutes instead of 15
-- (JJ: "Can we shorten that respawn timer to like 5 minutes?", farming its 64 Tusker Guards). Its two linked generators
-- (0x70105022: 11 Tusker Guards, 16 Drudge Ravagers, 8 Drudge Stalkers; 0x7010507B: 53 Tusker Guards, 19 Tusker Slaves,
-- 8 Virindi Servants, a Virindi Master) become the 5-minute linkable generator (7924, delay 300) in place of the
-- 15-minute one (3955, delay 900). The other two Black Spawn Dens (0103, 0104) are left alone. Reload landblock 0105.
UPDATE landblock_instance SET weenie_Class_Id = 7924 WHERE guid IN (0x70105022, 0x7010507B) AND weenie_Class_Id IN (3955, 7924);
