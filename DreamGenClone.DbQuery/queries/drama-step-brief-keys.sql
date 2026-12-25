-- Keys of the brief object for a single Drama step plan.
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 180) AS value_head
FROM DramaSteps d,
     json_each(json_extract(d.PlanJson, '$.brief')) j
WHERE d.SessionId = '{{id}}'
  AND d.StepIndex = 5
  AND d.Attempt = 1
ORDER BY j.key;
