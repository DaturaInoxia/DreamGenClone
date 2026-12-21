SELECT s.SessionId, s.ScenarioId, s.Status, s.SeedValue, s.HeadStepIndex,
       s.CreatedUtc, s.UpdatedUtc,
       (SELECT COUNT(*) FROM DramaSteps d WHERE d.SessionId = s.SessionId) AS StepRows,
       (SELECT COUNT(*) FROM DramaSteps d WHERE d.SessionId = s.SessionId AND d.Status = 'Committed') AS CommittedSteps,
       (SELECT COUNT(*) FROM DramaLlmCalls c WHERE c.SessionId = s.SessionId) AS LlmCalls,
       (SELECT COALESCE(SUM(LENGTH(c.RequestJson)), 0) FROM DramaLlmCalls c WHERE c.SessionId = s.SessionId) AS PromptBytes,
       (SELECT COUNT(*) FROM DramaFacts f WHERE f.SessionId = s.SessionId AND f.FactTypeId = 'group-scene') AS GroupSceneFacts,
       (SELECT COUNT(*) FROM DramaStateSnapshots x WHERE x.SessionId = s.SessionId) AS Snapshots
FROM DramaSessions s
ORDER BY s.UpdatedUtc DESC;
