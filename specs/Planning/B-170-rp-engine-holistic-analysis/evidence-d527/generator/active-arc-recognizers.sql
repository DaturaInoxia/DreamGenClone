SELECT EntryId, Version, Scope, Status, Origin, PackVersion, Title, PayloadHash,
       CreatedUtc, CreatedBy
FROM DramaCatalogEntries
WHERE Kind = 'ArcRecognizer'
  AND Status = 'Active'
ORDER BY EntryId, Scope, Version;
