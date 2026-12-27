-- Principal agents' riskTolerance at the head (for the ladder act Feasibility test).
-- {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(a.value, '$.displayName') AS agent,
       json_extract(a.value, '$.role') AS role,
       round(json_extract(a.value, '$.dims."disposition.riskTolerance"'), 2) AS riskTolerance
FROM DramaStateSnapshots s,
     json_each(s.StateJson, '$.agents') a
WHERE s.SessionId = '{{id}}'
  AND json_extract(a.value, '$.principal') = 1
  AND s.StepIndex = (SELECT MAX(StepIndex) FROM DramaStateSnapshots WHERE SessionId = '{{id}}')
ORDER BY json_extract(a.value, '$.role'), agent;
