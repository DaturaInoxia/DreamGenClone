-- D-568 acceptance: per-step status/kind and the cover/facade/speech facts for a session
SELECT s.StepIndex,
       s.Status,
       s.Kind,
       (SELECT group_concat(f.FactTypeId || ArgsJson, ' | ') FROM DramaFacts f
         WHERE f.SessionId = s.SessionId AND f.StepIndex = s.StepIndex
           AND (f.FactTypeId LIKE 'cover%' OR f.FactTypeId LIKE '%facade%' OR f.FactTypeId = 'speech-mode'
                OR f.FactTypeId LIKE 'concealment%' OR f.FactTypeId LIKE 'encounter-frame%')) AS frameFacts
FROM DramaSteps s
WHERE s.SessionId = '{{id}}'
ORDER BY s.StepIndex, s.Attempt;