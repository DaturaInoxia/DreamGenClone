-- A session's PinnedCatalogJson: top-level keys, fact-type pins and a target fact type (temporary analysis).
SELECT json_extract(PinnedCatalogJson, '$') AS Pinned FROM DramaSessions WHERE SessionId='{{id}}';
