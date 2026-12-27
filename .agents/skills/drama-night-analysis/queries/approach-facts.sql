-- Approach/courtship/display/debt facts across a session, to see which man each pair fact names.
-- {{id}} = Drama session GUID.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('courted','wife-desire-other','desire-spoken','advance-started','displayed','display-answered',
                     'display-response','advance-answered','noticed','rival-one-up','chose','compared','kept-guessing',
                     'cast-admitted','arrived','moved')
ORDER BY StepIndex, FactTypeId, ArgsJson;
