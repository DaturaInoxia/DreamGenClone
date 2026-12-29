-- D-603: the husband's verifier contract at step 14 attempt 4, and whether it carries the wife's residue clause.
WITH call AS (
  SELECT json_extract(RequestJson, '$.user') AS u
  FROM DramaLlmCalls
  WHERE CallId = 'd9448e2583cb47b3a01276887c39c21f'
),
parsed AS (
  SELECT substr(u, instr(u, '{'), instr(u, 'Return the violations JSON object only.') - instr(u, '{')) AS j
  FROM call
)
SELECT json_extract(value, '$.agentId') AS AgentId,
       instr(json_extract(value, '$.contract'), 'On Tits') AS OnTitsInContract,
       substr(json_extract(value, '$.contract'), 1, 900) AS ContractHead,
       substr(json_extract(value, '$.perceivedContext'), 24000, 1200) AS ContextSnippet
FROM parsed, json_each(parsed.j, '$.positions')
WHERE json_extract(value, '$.agentId') = 'e5043e83-e414-4ced-9f79-239623df0ab3';
