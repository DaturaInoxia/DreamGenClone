-- D-588: every candidate at a step, with eligibility and salience
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.salience') AS salience,
       json_extract(c.value, '$.failed') AS failed
FROM DramaSteps s, json_each(s.EligibilityJson, '$.candidates') c
WHERE s.SessionId = '{{id}}' AND s.StepIndex = {{step}}
ORDER BY json_extract(c.value, '$.salience') DESC;