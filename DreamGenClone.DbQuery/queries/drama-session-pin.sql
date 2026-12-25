-- The pinned catalog's leading JSON (the pack identity the session pinned).
SELECT substr(PinnedCatalogJson, 1, 400) AS pinned
FROM DramaSessions
WHERE SessionId = '{{id}}';
