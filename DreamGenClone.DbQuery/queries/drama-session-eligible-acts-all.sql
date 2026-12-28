-- List eligible act, finish, cover, and brief candidates across all committed steps of a session ({{id}} = session GUID).
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS committed,
       json_extract(c.value, '$.storyletId') AS candidate,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 2) AS interest,
       ROUND(CAST(json_extract(c.value, '$.salience') AS REAL), 2) AS salience
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Status = 'Committed'
  AND json_extract(c.value, '$.eligible') = 1
  AND (json_extract(c.value, '$.storyletId') LIKE 'act.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'finish%'
       OR json_extract(c.value, '$.storyletId') LIKE 'cover.%'
       OR json_extract(c.value, '$.storyletId') LIKE 'brief.%')
ORDER BY s.StepIndex, candidate;
