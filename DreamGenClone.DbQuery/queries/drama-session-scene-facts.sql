-- scene-open / scene-close facts with encounter for session 9aed5daa ({{id}} = session GUID).
SELECT StepIndex, FactTypeId, ArgsJson
FROM DramaFacts
WHERE SessionId = '{{id}}' AND FactTypeId IN ('scene-open','scene-close')
ORDER BY StepIndex;
