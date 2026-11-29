-- Undo the 2026-11-26 awakening retirement on THIS database.
-- The retired rows are operator-created versions; deleting them lets the Active ContentPack version
-- become the head again on the next catalog query (no re-seed needed, though a re-seed is harmless).
DELETE FROM DramaCatalogEntries
WHERE Status = 'Retired' AND Origin = 'Operator' AND CreatedBy = 'operator'
  AND (EntryId LIKE 'awaken.%' OR EntryId LIKE 'reawaken.%' OR EntryId LIKE 'theme.wife-reawakening.%' OR EntryId = 'tendency.wife-reawakening');