-- Display candidates per step with their bound other man, eligibility, failed clauses and interest.
-- {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.bindings.other') AS other,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 3) AS interest
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND json_extract(c.value, '$.storyletId') LIKE 'display.%'
ORDER BY s.StepIndex, storylet, other;
