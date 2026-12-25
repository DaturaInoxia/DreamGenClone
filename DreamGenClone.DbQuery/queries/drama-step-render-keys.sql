-- Top-level keys of the stored render result for a single Drama step.
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 180) AS value_head
FROM DramaSteps d,
     json_each(d.RendersJson) j
WHERE d.SessionId = '{{id}}'
  AND d.StepIndex = 9
  AND d.Attempt = 1
ORDER BY j.key;
