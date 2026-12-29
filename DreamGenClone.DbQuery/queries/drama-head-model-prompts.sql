-- One JSON object per model call at a session's head step, for comparing actual writer and verifier instructions.
SELECT json_object(
         'stepId', c.StepId,
         'role', c.Role,
         'purpose', c.Purpose,
         'model', c.ModelIdentifier,
         'createdUtc', c.CreatedUtc,
         'request', c.RequestJson
       ) AS modelCall
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:' ||
      (SELECT MAX(d.StepIndex) FROM DramaSteps d WHERE d.SessionId = '{{id}}') || ':%'
ORDER BY c.CreatedUtc;
