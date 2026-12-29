-- One-off: the session's identity — scenario, status, head, pin length, resolved setup length.
SELECT SessionId, ScenarioId, Status, HeadStepIndex, length(PinnedCatalogJson) AS PinLen, length(ResolvedSetupJson) AS SetupLen, CreatedUtc
FROM DramaSessions
WHERE SessionId = '{{id}}';