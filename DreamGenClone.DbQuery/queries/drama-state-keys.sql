-- Top-level keys of the committed Drama state at a step (defaults to the head).
SELECT j.key,
       j.type,
       substr(CAST(j.value AS TEXT), 1, 220) AS value_head
FROM DramaStateSnapshots s,
     json_each(s.StateJson) j
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex = (SELECT MAX(StepIndex) FROM DramaStateSnapshots WHERE SessionId = '{{id}}')
ORDER BY j.key;
