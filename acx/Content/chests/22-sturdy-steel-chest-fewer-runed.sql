-- Project ACX (2026-12-31): a quarter of the Runed weapons from the Sturdy Steel Chest (24476; JJ: "I think the drop rate on
-- those should be turned down"). About 4 to 24 chests instead of 16 (JJ's own night: 21 from 29).
-- The chest fills three places: one always normal loot, two picked. Each normal-loot row can be picked once, and what is left
-- is then scaled up, so the 24 weapons' own step goes from 0.009 to 0.0012, not to a quarter of it (that gave 6.7).
-- A place that is no longer a Runed weapon is a normal-loot place. Diviner Pheraion's and Acolyte Herren's chests keep theirs.
-- Re-runnable.
UPDATE weenie_properties_generator g
JOIN (SELECT id, ROW_NUMBER() OVER (ORDER BY id) AS n FROM weenie_properties_generator
      WHERE object_Id = 24476 AND weenie_Class_Id <> 449) r ON r.id = g.id
SET g.probability = 0.15 + 0.0012 * r.n;
