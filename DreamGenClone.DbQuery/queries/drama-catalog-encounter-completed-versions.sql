-- Which catalog row serves the fact type, and what provenance it carries after the reseed.
SELECT Version, Status, Origin, PackVersion, CreatedUtc, PayloadHash,
       substr(SourceJson, 1, 200) AS SourceJsonHead
FROM DramaCatalogEntries
WHERE Kind = 'FactType' AND EntryId = 'encounter-completed'
ORDER BY Version, CreatedUtc;
