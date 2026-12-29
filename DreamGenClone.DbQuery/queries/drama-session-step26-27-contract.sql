-- Plan storylet + selected positions contract for steps 26 and 27 ({{id}} = session GUID).
SELECT StepIndex, Attempt,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.picked') AS picked,
       json_extract(PlanJson, '$.positions') AS positions
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex IN (26, 27)
ORDER BY StepIndex, Attempt;
