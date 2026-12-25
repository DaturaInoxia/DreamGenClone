-- Top-level keys of a single Drama step plan, for targeted JSON extraction during an audit.
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 120) AS value_head
FROM DramaSteps d,
     json_each(d.PlanJson) j
WHERE d.SessionId = '{{id}}'
  AND d.StepIndex = 5
  AND d.Attempt = 1
ORDER BY j.key;
