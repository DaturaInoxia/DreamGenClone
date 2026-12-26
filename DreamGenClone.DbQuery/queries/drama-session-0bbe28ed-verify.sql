-- Verification attempts/violations for steps 9-12 of session 0bbe28ed ({{id}} = session GUID).
SELECT s.StepIndex, s.Attempt AS rowAttempt,
       json_extract(a.value, '$.attempt') AS attemptNo,
       json_extract(a.value, '$.pass') AS pass,
       (SELECT group_concat(json_extract(v.value, '$.class') || ': ' || json_extract(v.value, '$.evidence'), ' || ')
          FROM json_each(a.value, '$.violations') v) AS violations
FROM DramaSteps s, json_each(s.VerificationJson, '$.attempts') a
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex BETWEEN 9 AND 12
ORDER BY s.StepIndex, s.Attempt, attemptNo;
