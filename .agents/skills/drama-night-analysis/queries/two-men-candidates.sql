-- Candidates that bind both other men (other + other2), or group storylets, per step.
-- {{id}} = Drama session GUID. Shows why a both-men beat was or was not eligible.
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.bindings.other') AS other,
       json_extract(c.value, '$.bindings.other2') AS other2,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       ROUND(CAST(json_extract(c.value, '$.salience') AS REAL), 1) AS salience
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND (json_extract(c.value, '$.bindings.other2') IS NOT NULL
       OR json_extract(c.value, '$.storyletId') LIKE 'group.%')
ORDER BY s.StepIndex, storylet;
