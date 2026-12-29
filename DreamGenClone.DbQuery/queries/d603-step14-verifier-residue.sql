-- D-603: does the step-14 attempt-4 verifier prompt carry the step-12 Public finish fact in a position's perceivedContext?
SELECT CallId, Role, Purpose, length(RequestJson) AS RequestLength,
       instr(RequestJson, 'On Tits') AS onTitsAt,
       instr(RequestJson, 'Dean') AS deanAt
FROM DramaLlmCalls
WHERE SessionId = '9aed5daa-1168-4463-9620-fdeb0bde2cc2'
  AND StepId LIKE '%:step:14:4'
ORDER BY CreatedUtc;
