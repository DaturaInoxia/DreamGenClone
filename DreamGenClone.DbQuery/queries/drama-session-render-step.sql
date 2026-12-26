-- Render response for one step (edit StepId LIKE).
SELECT 29Id, ResponseText FROM DramaLlmCalls WHERE SessionId='{{id}}' AND Purpose='render' AND 29Id LIKE '%:29:29:%' ORDER BY CreatedUtc;
