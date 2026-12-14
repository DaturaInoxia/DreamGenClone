-- The pack the session pinned and the pack the DB serves now. A mismatch means the old session keeps the old content.
SELECT 'served' AS source, PackId, PackVersion, substr(PackHash, 1, 16) AS Hash, AppliedUtc, ReportJson
FROM DramaContentPackState;
SELECT 'session-pin', json_extract(PinnedCatalogJson, '$.packId'), json_extract(PinnedCatalogJson, '$.packVersion'),
       substr(json_extract(PinnedCatalogJson, '$.packHash'), 1, 16), CreatedUtc, Status
FROM DramaSessions
WHERE SessionId = '{{id}}';
