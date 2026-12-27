-- One Drama step's attempts ({{id}} = SessionId; edit StepIndex): plan, page, verification and failure.
SELECT StepId,
       StepIndex,
       Attempt,
       Status,
       Kind,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       PlanJson,
       RendersJson,
       VerificationJson,
       FailureJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 10
ORDER BY Attempt;
