-- D-603: which verifier position's perceivedContext at step 14 attempt 4 carries the step-12 finish fact?
SELECT json_extract(value, '$.agentId') AS AgentId,
       instr(json_extract(value, '$.perceivedContext'), 'On Tits') AS OnTitsInContext,
       instr(json_extract(value, '$.contract'), 'On Tits') AS OnTitsInContract,
       instr(json_extract(value, '$.render'), 'On Tits') AS OnTitsInRender
FROM json_each(
  (SELECT RequestJson FROM DramaLlmCalls WHERE CallId = 'd9448e2583cb47b3a01276887c39c21f'),
  '$.positions');
