-- D-603: what does the husband's writer prompt contract say about the residue at step 14 attempt 4?
WITH call AS (
  SELECT RequestJson FROM DramaLlmCalls WHERE CallId = '147cb613b67f4cb6abf74d43e0e3d02f'
)
SELECT instr(RequestJson, 'On Tits') AS onTitsAt,
       instr(RequestJson, 'Dean finished') AS deanFinishedAt,
       instr(RequestJson, 'residue') AS residueAt,
       instr(RequestJson, 'finish') AS finishAt,
       instr(RequestJson, 'Ken') AS kenAt,
       substr(
         json_extract(RequestJson, '$.user'),
         max(1, instr(json_extract(RequestJson, '$.user'), 'residue') - 500),
         1200) AS Snippet
FROM call;
