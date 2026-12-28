-- D-590f: route beats and scene open/close lifecycle for one session, used to verify that a route opens a later encounter after a close.
SELECT StepIndex, FactTypeId, ArgsJson
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND (FactTypeId IN ('scene-open', 'scene-close', 'slipped-away', 'cover', 'intimacy-step')
       OR FactTypeId LIKE 'advance-%')
ORDER BY StepIndex, FactTypeId, ArgsJson;
