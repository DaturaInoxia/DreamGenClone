-- D-603: identify each step-14 attempt-4 position prompt by its SELF appearance line.
SELECT CallId,
       length(RequestJson) AS RequestLength,
       substr(
         json_extract(RequestJson, '$.user'),
         instr(json_extract(RequestJson, '$.user'), 'You look like:'),
         260) AS Look,
       instr(RequestJson, 'On Tits') AS onTitsAt
FROM DramaLlmCalls
WHERE SessionId = '9aed5daa-1168-4463-9620-fdeb0bde2cc2'
  AND StepId LIKE '%:step:14:4'
  AND Role = 'DramaRender'
ORDER BY CreatedUtc;
