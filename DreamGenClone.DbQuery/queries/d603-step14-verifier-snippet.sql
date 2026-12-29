-- D-603: context around the step-12 finish fact inside the step-14 verifier prompt.
SELECT substr(
         json_extract(RequestJson, '$.user'),
         instr(json_extract(RequestJson, '$.user'), 'On Tits') - 1600,
         2400) AS Snippet
FROM DramaLlmCalls
WHERE CallId = 'd9448e2583cb47b3a01276887c39c21f';
