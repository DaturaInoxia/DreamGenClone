-- D-603: identify the two step-14 attempt-4 position prompts that carry the wife's residue clause.
SELECT CallId,
       substr(RequestJson, 1, 700) AS RequestHead,
       instr(RequestJson, 'You are Becky') AS hasBecky,
       instr(RequestJson, 'You are Ken') AS hasKen,
       instr(RequestJson, 'You are Dean') AS hasDean
FROM DramaLlmCalls
WHERE CallId IN ('dd6499f5fa704ddbac6e6f12eeaca5ae', 'e7d6b912561b415f9c10e7179ce7f2fc');
