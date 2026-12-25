-- Stored verification pass/fail and extraction/reconciliation summaries per step.
SELECT d.StepIndex,
       json_extract(d.VerificationJson, '$.attempts') AS attempts,
       json_extract(d.VerificationJson, '$.extraction.discarded') AS discarded,
       json_extract(d.VerificationJson, '$.reconciliation') AS reconciliation
FROM DramaSteps d
WHERE d.SessionId = '{{id}}'
ORDER BY d.StepIndex, d.Attempt;
