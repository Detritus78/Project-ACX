-- Project ACX (2027-01-01): the 55 rare melee and missile weapons brought together (JJ: "this is an unnaceptable spread", "What if we
-- get rid of all the CB and CS and just put AC on every weapon", "keep rends though", "On those that are the same we could add a
-- slayer to one of them", "go ahead and build it on Preview").
--   * Every one has Armor Cleaving (retail's, value 1: half the target's armor with its level 8 spells,
--     WorldObject.GetArmorCleavingMod); Biting Strike and Crushing Blow are off. Retail gave 11 of the 55 cleaving, and that
--     decided who was best in every class.
--   * Rends, damage, spells and item levels stay retail's, but for three: the Black Thistle had no rend (slash now), and the Feathered
--     Razor's and Assassin's Whisper's multipliers (2.2, 2.0) become the other crossbows' 2.95.
--   * Slayers: in every group of the same class and damage type one weapon has none and the others have one; retail's 11 Human
--     slayers (for PvP) are monsters now. New ones x1.2, a changed one keeps its multiplier.
-- Bench (/acxgear <wcid> 275 wield=430|385 single=1 dummy=1 cantrips=0; ~/Work/ac/notes/rare-thrown-2027-01-01/matrix-result.txt), hits
-- to kill against the same kind of loot, rended and fully tinked: +3% (-20..+81) before, +58% (+31..+88) now; against our loot
-- with one extra property +7%, with two -4% (level 200: +17, +6; level 120: +49, +34).
-- The six casters are left as they are (no caster bench), but for two Human slayers that are monsters now. Re-runnable.
DROP TEMPORARY TABLE IF EXISTS acx_rare_slayers, acx_rares;
CREATE TEMPORARY TABLE acx_rares (wcid INT UNSIGNED PRIMARY KEY);
INSERT INTO acx_rares (wcid) VALUES (30302),(30303),(30304),(30305),(30306),(30307),(30308),(30309),(30345),(30346),(30347),(30348),(30349),(30350),(30351),
    (42662),(42663),(42664),(42665),(42666),(45436),(45437),(45438),(45439),(45440),(45441),(45442),(45443),(45444),(45445),(45446),(45447),(45448),(45449),(45450),
    (45451),(45452),(45453),(45454),(45455),(45456),(45457),(45458),(45459),(45460),(45461),(45462),(45463),(45464),(45465),(45466),(45467),(45468),(45469),(45470);

-- Armor Cleaving (155) in place of Crushing Blow (136) and Biting Strike (147)
DELETE f FROM weenie_properties_float f JOIN acx_rares r ON r.wcid = f.object_Id WHERE f.type IN (136, 147, 155);
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT wcid, 155, 1 FROM acx_rares;

-- the three fixes
DELETE FROM weenie_properties_int WHERE object_Id = 45441 AND type = 179;
INSERT INTO weenie_properties_int (object_Id, type, value) VALUES (45441, 179, 8);                       -- Black Thistle: Slash Rending
UPDATE weenie_properties_float SET value = 2.95 WHERE object_Id IN (30306, 30309) AND type = 63;         -- Feathered Razor, Assassin's Whisper

-- slayers: creature type (166) and multiplier (138)
CREATE TEMPORARY TABLE acx_rare_slayers (wcid INT UNSIGNED PRIMARY KEY, creature INT, multiplier DOUBLE);
INSERT INTO acx_rare_slayers (wcid, creature, multiplier) VALUES
    (30376, 34, 1.25),   -- Orb of the Ironsea: Moarsman (caster; was Human)
    (43848, 22, 1.25),   -- Heart of Darkest Flame: Shadow (caster; was Human)
    (45465, 2, 1.2),   -- Morrigan's Vanity: Banderling
    (45438, 99, 1.2),   -- Count Renari's Equalizer: GearKnight
    (45470, 44, 1.15),   -- Steel Butterfly: Grievver
    (45460, 82, 1.2),   -- Staff of Tendrils: Thrungus
    (45448, 13, 1.15),   -- Star of Tukal: Golem
    (45456, 47, 1.2),   -- Staff of All Aspects: Crystal
    (45452, 81, 1.2),   -- Pillar of Fearlessness: Ruschk
    (45461, 19, 1.25),   -- Brador's Frozen Eye: Virindi
    (45436, 100, 1.2),   -- Bearded Axe of Souia-Vey: Gurog
    (45459, 75, 1.2),   -- Spirit Shifting Staff: Burun
    (45443, 3, 1.18),   -- Pitfighter's Edge: Drudge
    (45462, 30, 1.2),   -- Defiler of Milantos: Skeleton
    (45468, 89, 1.2),   -- Malachite Slasher: Mukkir
    (45445, 83, 1.2),   -- Zharalim Crookblade: ViamontianKnight
    (45467, 34, 1.2),   -- Hevelio's Half-Moon: Moarsman
    (45455, 8, 1.2),   -- Tri-Blade Spear: Tusker
    (45451, 4, 1.2),   -- Champion's Demise: Mosswart
    (42663, 14, 1.2),   -- Revenant's Scythe: Undead
    (42665, 6, 1.25),   -- Itaka's Naginata: Tumerok
    (30351, 15, 1.2),   -- Dragonspine Bow: Gromnie
    (30304, 22, 1.2),   -- Black Cloud Bow: Shadow
    (30350, 34, 1.2),   -- Corsair's Arc: Moarsman
    (30305, 79, 1.18),   -- Bloodmark Crossbow: Eater
    (30349, 26, 1.2);   -- Royal Ladle: Sclavus
DELETE i FROM weenie_properties_int i JOIN acx_rare_slayers s ON s.wcid = i.object_Id WHERE i.type = 166;
DELETE f FROM weenie_properties_float f JOIN acx_rare_slayers s ON s.wcid = f.object_Id WHERE f.type = 138;
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT wcid, 166, creature FROM acx_rare_slayers;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT wcid, 138, multiplier FROM acx_rare_slayers;
