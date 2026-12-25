-- All catalog rows for a fact type plus per-pack counts (temporary analysis).
SELECT Kind, EntryId, Version, Scope, PackVersion, Status, Origin FROM DramaCatalogEntries WHERE EntryId='time-jump';
SELECT PackVersion, COUNT(*) AS N FROM DramaCatalogEntries GROUP BY PackVersion ORDER BY PackVersion;
