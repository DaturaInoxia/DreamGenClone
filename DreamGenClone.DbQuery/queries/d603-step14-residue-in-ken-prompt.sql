-- D-603: check whether the husband's step-14 position prompt sees the step-12 Public finish fact.
SELECT CallId,
       length(RequestJson) AS RequestLength,
       instr(RequestJson, 'On Tits') AS onTitsAt,
       instr(RequestJson, 'finish') AS finishAt,
       substr(RequestJson, max(1, instr(RequestJson, 'On Tits') - 500), 1500) AS Snippet
FROM DramaLlmCalls
WHERE SessionId = '9aed5daa-1168-4463-9620-fdeb0bde2cc2'
  AND StepId LIKE '%:step:14:4'
  AND Role = 'DramaRender'
  AND RequestJson LIKE '%On Tits%';
