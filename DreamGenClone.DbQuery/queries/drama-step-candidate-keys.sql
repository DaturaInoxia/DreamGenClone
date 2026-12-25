-- Keys of the first candidate in a single Drama step's eligibility report.
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 160) AS value_head
FROM DramaSteps d,
     json_each(json_extract(d.EligibilityJson, '$.candidates[0]')) j
WHERE d.SessionId = '{{id}}'
  AND d.StepIndex = 5
  AND d.Attempt = 1
ORDER BY j.key;
