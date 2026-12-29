-- D-603: the SELF section of the two step-14 attempt-4 position prompts carrying the residue clause.
SELECT CallId,
       substr(json_extract(RequestJson, '$.user'), instr(json_extract(RequestJson, '$.user'), '## SELF'), 900) AS SelfSection,
       instr(RequestJson, 'Becky') AS hasBecky,
       instr(RequestJson, 'Ken') AS hasKen
FROM DramaLlmCalls
WHERE CallId IN ('dd6499f5fa704ddbac6e6f12eeaca5ae', 'e7d6b912561b415f9c10e7179ce7f2fc');
