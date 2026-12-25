-- A character definition's payload from the catalog. {{id}} = entry id (e.g. char.becky).
SELECT Kind, EntryId, Version, Status, PackVersion, PayloadJson
FROM DramaCatalogEntries
WHERE EntryId = '{{id}}'
ORDER BY Version DESC
LIMIT 1;
