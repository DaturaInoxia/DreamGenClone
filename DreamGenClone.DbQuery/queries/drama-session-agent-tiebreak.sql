-- D-593: the seeded agent tiebreak draws journaled on the act-selection beats of session d5d7bda7 ({{id}} = session GUID).
SELECT StepIndex,
       json_extract(d.value, '$.stream') AS stream,
       json_extract(d.value, '$.index') AS drawIndex,
       json_extract(d.value, '$.value') AS drawValue,
       json_extract(d.value, '$.purpose') AS purpose
FROM DramaSteps s,
     json_each(json_extract(s.PlanJson, '$.draws')) d
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND s.StepIndex IN (23, 24, 25, 26, 27)
ORDER BY s.StepIndex, drawIndex;
