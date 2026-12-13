-- Project ACX: retail Present Raids (Drudge balloons on Yaraq, Gurogs on Tufa) pick their next town once an hour instead
-- of every 15 minutes (JJ 2026-12-13: "Maybe once an hr?"). The Present Raids Stopgap (73224) loops via its ChooseTown
-- goto; its delay was 900 seconds. Re-runnable; takes effect when the stopgap is next created (restart).
UPDATE weenie_properties_emote_action a JOIN weenie_properties_emote e ON e.id = a.emote_Id
SET a.delay = 3600 WHERE e.object_Id = 73224 AND a.type = 67 AND a.message = 'ChooseTown';
