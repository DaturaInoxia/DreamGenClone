-- Session settings and pinned catalog for one Drama session ({{id}} = SessionId).
SELECT SessionId, Status, HeadStepIndex, SettingsJson, PinnedCatalogJson
FROM DramaSessions
WHERE SessionId = '{{id}}';