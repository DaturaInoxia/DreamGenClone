-- Step-34 eligibility for higher acts in c52586d4. {{id}} = Drama session GUID.
SELECT json_extract(c.value, '$.storyletId') AS storylet,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       substr(json_extract(c.value, '$.failedClauses'), 1, 500) AS failedClauses
FROM DramaSteps s, json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}' AND s.StepIndex = 34
  AND (json_extract(c.value, '$.storyletId') LIKE 'act.manual.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'act.oral.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'act.penetrative.%'
       OR json_extract(c.value, '$.storyletId') IN ('act.touch.clothed','act.hold','act.kiss','act.neck','act.grind.through-cloth'))
ORDER BY storylet;
