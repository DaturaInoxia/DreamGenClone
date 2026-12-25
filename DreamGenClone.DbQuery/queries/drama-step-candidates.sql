-- Selector candidates for a single Drama step (step 3), ordered by salience.
SELECT json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       round(json_extract(c.value, '$.interest'), 2) AS interest,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       json_extract(c.value, '$.bindings') AS bindings,
       round(json_extract(c.value, '$.salience'), 2) AS salience
FROM DramaSteps d,
     json_each(d.EligibilityJson, '$.candidates') c
WHERE d.SessionId = '{{id}}'
  AND d.StepIndex = 3
  AND d.Attempt = 1
ORDER BY json_extract(c.value, '$.salience') DESC
LIMIT 40;
