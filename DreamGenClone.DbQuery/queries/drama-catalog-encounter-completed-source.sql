-- What the seeded catalog row holds for the fact type the pack regenerated. The seeder keys its R-5 upgrade
-- rule on the payload hash, so a payload-identical entry is reported unchanged and its SourceJson is not rewritten.
SELECT Kind, EntryId, PackVersion, substr(SourceJson, 1, 400) AS SourceJsonHead, PayloadHash
FROM DramaCatalogEntries
WHERE Kind = 'FactType' AND EntryId = 'encounter-completed';
