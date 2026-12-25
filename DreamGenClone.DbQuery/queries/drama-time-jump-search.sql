-- Recent LLM calls mentioning time-jump and recent Drama sessions (temporary analysis; edit the LIKE needle).
SELECT SessionId, StepId, Role, Purpose, Attempt, length(ResponseText) AS ResLen, CreatedUtc FROM DramaLlmCalls WHERE ResponseText LIKE '%time-jump%' OR RequestJson LIKE '%time-jump%' OR ParsedJson LIKE '%time-jump%' ORDER BY CreatedUtc DESC LIMIT 12;
SELECT SessionId, Status, HeadStepIndex, CreatedUtc, UpdatedUtc FROM DramaSessions ORDER BY CreatedUtc DESC LIMIT 6;
