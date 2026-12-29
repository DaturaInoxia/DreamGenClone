-- One-off: the session's pinned catalog JSON.
SELECT PinnedCatalogJson
FROM DramaSessions
WHERE SessionId = '{{id}}';