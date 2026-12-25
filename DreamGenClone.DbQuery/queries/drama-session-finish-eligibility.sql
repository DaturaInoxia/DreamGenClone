-- finish.him eligibility after the private encounter's budget is spent (steps 26-34). {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       substr(json_extract(c.value, '$.failedClauses'), 1, 500) AS failedClauses
FROM DramaSteps s, json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex BETWEEN 26 AND 34
  AND json_extract(c.value, '$.storyletId') IN ('finish.him')
ORDER BY s.StepIndex;
