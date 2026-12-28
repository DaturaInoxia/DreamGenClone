-- D-590f: compact scene open/close + route facts for a session, ordered.
SELECT StepIndex, FactTypeId, ArgsJson
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('scene-open', 'scene-close', 'slipped-away', 'cover')
ORDER BY StepIndex, FactTypeId;
