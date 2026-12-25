-- Top-level keys of the stored verifier result for a single Drama step.
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 200) AS value_head
FROM DramaSteps d,
     json_each(d.VerificationJson) j
WHERE d.SessionId = '{{id}}'
  AND d.StepIndex = 9
  AND d.Attempt = 1
ORDER BY j.key;
