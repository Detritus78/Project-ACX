-- Project ACX (2026-12-28): the Red Rune Silveran weapons (level 140; Biting Strike ~30% + Crushing Blow 2x + Resistance Cleaving) were
-- +61..+139% over like-for-like loot (/acxgear <wcid> 140 wield=325|315 single=1 dummy=1 trims=1). They count as hard (JJ: "I think they
-- are hard to get.. Look up the quest for it please then decide"): the Whispering Blade or Rossu Morta chapterhouse (access and
-- infiltration chain, 20 h waits), then ONE faction token per character (PlayerReceived...Token, max solves 1) for a Stamped Silveran
-- Ingot. Cap +50%: each loses its Biting Strike: Axe +44, Claw +48, Dagger +28, Greatsword +53, Mace +44, Spear +55, Staff +60,
-- Sword +54, Atlatl +50, Bow +49, Crossbow +51. The Slashing Silveran Wand (a caster) waits for the caster bench.
-- Nobody on Live owned one (checked 12-28), so no shard migration. Re-runnable.
DELETE FROM weenie_properties_float WHERE type = 147 AND object_Id IN (33050, 33053, 33058, 33064, 33097, 33111, 33116, 33121, 33126, 41083, 87555);   -- CriticalFrequency
