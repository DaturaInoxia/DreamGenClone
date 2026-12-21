SELECT Kind, EntryId, Version, Scope, Status, Origin, PackVersion, Title, PayloadHash,
       CreatedUtc, CreatedBy
FROM DramaCatalogEntries
WHERE Origin = 'Operator'
ORDER BY Kind, EntryId, Version;
