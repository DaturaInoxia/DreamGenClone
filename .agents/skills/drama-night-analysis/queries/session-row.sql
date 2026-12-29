-- Session row for a session GUID: pinned pack, status, timestamps. {{id}} = session GUID.
SELECT SessionId, Status, HeadStepIndex, ProjectionStepIndex, CreatedUtc, UpdatedUtc,
       substr(PinnedCatalogJson, 1, 200) AS pinnedHead
FROM DramaSessions
WHERE SessionId = '{{id}}';