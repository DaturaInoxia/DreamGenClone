-- Eligibility report candidates for a step window: id, eligible, salience, failed clauses.
-- {{id}} = Drama session GUID.
SELECT e.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.salience') AS salience,
       (SELECT group_concat(f.value, ' | ') FROM json_each(json_extract(c.value, '$.failed')) f) AS failed
FROM DramaSteps e, json_each(e.EligibilityJson, '$.candidates') c
WHERE e.SessionId = '{{id}}' AND e.Attempt = 1
ORDER BY e.StepIndex, json_extract(c.value, '$.eligible') DESC, json_extract(c.value, '$.salience') DESC;