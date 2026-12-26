-- Render prompt for one step (edit StepId LIKE).
SELECT StepId, RequestJson FROM DramaLlmCalls WHERE SessionId='{{id}}' AND Purpose='render' AND (StepId LIKE '%:step:10:%' OR StepId LIKE '%:step:28:%') ORDER BY StepId, CreatedUtc;
