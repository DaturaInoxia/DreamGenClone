-- Eligibility of display/flash/facade/lead-up/act candidates at steps 28-35 of session 827f0dcc ({{id}} = session GUID).
SELECT s.StepIndex,
       s.Attempt,
       json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 3) AS interest,
       ROUND(CAST(json_extract(c.value, '$.salience') AS REAL), 3) AS salience
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex BETWEEN 28 AND 35
  AND s.Attempt = 1
  AND (json_extract(c.value, '$.storyletId') LIKE 'display.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'facade.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'publicfacade.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'frame.cover.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'cover.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'act.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'om.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'wife.%')
ORDER BY s.StepIndex, storyletId;
