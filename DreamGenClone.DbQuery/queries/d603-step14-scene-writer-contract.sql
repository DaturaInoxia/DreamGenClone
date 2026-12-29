-- D-603: the scene writer prompt excerpt around the private-thought/interiority wording for step 14 attempt 4.
SELECT CallId,
       substr(
         json_extract(RequestJson, '$.user'),
         max(1, instr(json_extract(RequestJson, '$.user'), 'private thought') - 600),
         2200) AS Snippet
FROM DramaLlmCalls
WHERE CallId = 'b835ed84e38f4fd982ab5db2d0380e33';
