-- Storylets of steps 1-27 ({{id}} = session GUID).
SELECT StepIndex, Attempt, Status, json_extract(PlanJson, '$.storyletId') AS storylet
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex BETWEEN 1 AND 27
ORDER BY StepIndex, Attempt;
