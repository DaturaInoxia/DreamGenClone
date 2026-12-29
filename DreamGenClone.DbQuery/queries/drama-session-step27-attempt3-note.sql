-- Step 27 attempt 3 plan direction note and draws ({{id}} = session GUID).
SELECT json_extract(PlanJson, '$.agentDirection.note') AS note,
       json_extract(PlanJson, '$.draws') AS draws,
       json_extract(PlanJson, '$.encounterId') AS encounterId,
       json_extract(PlanJson, '$.brief.sceneNumber') AS sceneNumber
FROM DramaSteps WHERE SessionId = '{{id}}' AND StepIndex = 27 AND Attempt = 3;
