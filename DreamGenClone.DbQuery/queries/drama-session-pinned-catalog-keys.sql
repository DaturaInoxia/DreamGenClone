-- Top-level keys of a Drama session's pinned catalog, for identifying its pinned content shape.
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 160) AS value_head
FROM DramaSessions s,
     json_each(s.PinnedCatalogJson) j
WHERE s.SessionId = '{{id}}'
ORDER BY j.key;
