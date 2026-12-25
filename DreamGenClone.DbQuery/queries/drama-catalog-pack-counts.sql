-- Catalog row counts per PackVersion and the time-jump row (temporary analysis).
SELECT PackVersion, COUNT(*) AS N FROM DramaCatalogEntries GROUP BY PackVersion ORDER BY PackVersion;
SELECT Kind, EntryId, Version, Scope, PackVersion, Status FROM DramaCatalogEntries WHERE EntryId='time-jump';
