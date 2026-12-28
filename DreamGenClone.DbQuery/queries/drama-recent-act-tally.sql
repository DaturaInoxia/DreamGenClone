-- D-593: committed act/finish beats for the recent Drama sessions, to measure how often the grind family is picked.
SELECT s.SessionId,
       s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS storyletId
FROM DramaSteps s
WHERE s.Status = 'Committed'
  AND (json_extract(s.PlanJson, '$.storyletId') LIKE 'act.%'
       OR json_extract(s.PlanJson, '$.storyletId') LIKE 'finish.him'
       OR json_extract(s.PlanJson, '$.storyletId') LIKE 'finish.her')
  AND s.CreatedUtc >= '2026-12-20'
ORDER BY s.SessionId, s.StepIndex;
