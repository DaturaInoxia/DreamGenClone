-- D-603: parse the embedded verifier request JSON and report which position's perceivedContext carries the finish fact.
WITH call AS (
  SELECT json_extract(RequestJson, '$.user') AS u
  FROM DramaLlmCalls
  WHERE CallId = 'd9448e2583cb47b3a01276887c39c21f'
),
parsed AS (
  SELECT substr(
           u,
           instr(u, '{'),
           instr(u, 'Return the violations JSON object only.') - instr(u, '{')) AS j
  FROM call
)
SELECT json_extract(value, '$.agentId') AS AgentId,
       instr(json_extract(value, '$.perceivedContext'), 'On Tits') AS OnTitsInContext,
       instr(json_extract(value, '$.contract'), 'On Tits') AS OnTitsInContract,
       instr(json_extract(value, '$.render'), 'On Tits') AS OnTitsInRender
FROM parsed, json_each(parsed.j, '$.positions');
