-- The content pack pinned by one Drama session. {{id}} = Drama session GUID.
SELECT SessionId,
       Status,
       json_extract(PinnedCatalogJson, '$.packId') AS packId,
       json_extract(PinnedCatalogJson, '$.packVersion') AS packVersion,
       substr(json_extract(PinnedCatalogJson, '$.packHash'), 1, 16) AS packHash,
       CreatedUtc
FROM DramaSessions
WHERE SessionId = '{{id}}';
