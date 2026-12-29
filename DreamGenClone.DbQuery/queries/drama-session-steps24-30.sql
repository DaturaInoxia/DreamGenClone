-- Steps 24-30 storylets/status of session 9aed5daa ({{id}} = session GUID).
SELECT StepIndex, Attempt, Status, json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.positions[0].contract.stopCondition') AS stopCondition
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex BETWEEN 24 AND 30
ORDER BY StepIndex, Attempt;
