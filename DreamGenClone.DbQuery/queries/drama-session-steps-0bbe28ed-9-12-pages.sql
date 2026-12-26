-- Steps 9-12 of session 0bbe28ed ({{id}} = session GUID): storylet, page text, failure code/message, verification attempts/violations.
SELECT StepIndex, Attempt, Status,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(RendersJson, '$.scene') AS page,
       json_extract(FailureJson, '$.code') AS failCode,
       json_extract(FailureJson, '$.message') AS failMessage
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 9 AND 12
ORDER BY StepIndex, Attempt;
