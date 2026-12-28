-- Project ACX (2026-12-27/28): quest weapons over their cap (JJ: +10% over like-for-like loot, "the most I am okay with being over is
-- 50% for any hard quest item"; the kit Ultimate Singularity and the Colosseum weapons count as hard). Benched on the even dummy
-- (/acxgear <wcid> single=1 dummy=1 trims=1); each loses whole specials (JJ: "the last 7 I wouldnt touch"):
--   Ultimate Singularity, Weapon Upgrade Kit versions (wield 400): the Armor Cleaving 100% the kit adds: +123..+156% -> +35..+55%;
--     the Greatsword +130% -> +42%; the Dagger also its Crushing Blow: +219% -> +50%
--   Sickle of Azaxis (35630): Crushing Blow and Resistance Cleaving: +151% -> +23% (hard, cap 50)
--   Demon Swarm Sword (35804): Crushing Blow: +71% -> +46% (hard, cap 50)
--   Jitte of Law (33622): Resistance Cleaving: +62% -> -2%
--   the kit's bow, crossbow and atlatl (wield 360): Armor Cleaving: +142/+150/+166% -> +50/+55/+62% (JJ 12-28 "Yes, remove AC")
--   Rynthid Tentacle Bow (51988): Crushing Blow: +93% -> +45% (hard, cap 50)
-- Nobody on Live owned one of the first group (checked 12-27); the launchers are checked before the push. Re-runnable.
DELETE FROM weenie_properties_float WHERE type = 155 AND object_Id IN (41879, 41882, 41883, 41884, 41887, 41888, 41889, 41890, 41880, 41881, 70970);   -- IgnoreArmor
DELETE FROM weenie_properties_float WHERE type = 136 AND object_Id IN (41882, 35630, 35804, 51988);                                       -- CriticalMultiplier
DELETE FROM weenie_properties_int WHERE type = 263 AND object_Id IN (35630, 33622);                                                -- ResistanceModifierType
DELETE FROM weenie_properties_float WHERE type = 157 AND object_Id IN (35630, 33622);                                              -- ResistanceModifier
