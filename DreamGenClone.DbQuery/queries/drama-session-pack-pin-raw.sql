-- Raw pinned-catalog header for a Drama session, to discover its pin shape. {{id}} = Drama session GUID.
SELECT substr(PinnedCatalogJson, 1, 600) AS PinnedCatalogHead
FROM DramaSessions
WHERE SessionId = '{{id}}';
