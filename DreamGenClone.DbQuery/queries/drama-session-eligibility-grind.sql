-- D-593: why a grind keeps winning - eligible acts, salience and utility inputs at steps 22-27 of session d5d7bda7 ({{id}} = session GUID).
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       ROUND(CAST(json_extract(c.value, '$.salience') AS REAL), 4) AS salience,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 4) AS interest,
       ROUND(CAST(json_extract(c.value, '$.intentionStrength') AS REAL), 4) AS intentionStrength,
       ROUND(CAST(json_extract(c.value, '$.crossingBias') AS REAL), 4) AS crossingBias
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND s.StepIndex IN (23, 24, 25, 26, 27)
  AND json_extract(c.value, '$.eligible') = 1
  AND (json_extract(c.value, '$.storyletId') LIKE 'act.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'finish%')
ORDER BY s.StepIndex, salience DESC, storyletId;
