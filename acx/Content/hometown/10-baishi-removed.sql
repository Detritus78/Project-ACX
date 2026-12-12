-- Project ACX: the Baishi hometown is gone (JJ 2026-12-12: "We are ditching those changes to baishi"). Removes what the old
-- 10-baishi.sql and 20-baishi-portal-gems.sql added (2026-11-24/25): the four NPCs placed in Baishi (Jhen-Ma Shih the
-- Shopkeep 1147, Collector 3920, Qing 42430, Haruko 42722; guids 0x7CD41100-0x7CD41103; Qing and Haruko still stand in
-- Shoushi as in retail) and the nine town portal gems added to the Shopkeep's stock. Re-runnable; after applying,
-- restart or acxreloadlandblock CD41.
DELETE FROM landblock_instance WHERE guid BETWEEN 0x7CD41100 AND 0x7CD41103;
DELETE FROM weenie_properties_create_list WHERE object_Id = 1147 AND destination_Type = 4 AND weenie_Class_Id IN (8973, 8976, 8977, 8978, 8979, 8980, 8981, 8983, 8984);
