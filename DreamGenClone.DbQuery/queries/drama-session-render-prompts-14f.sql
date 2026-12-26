-- Render prompts for selected steps of session 14f907b0 (edit StepId LIKE list).
SELECT StepId, PromptText FROM DramaLlmCalls WHERE SessionId='{{id}}' AND Purpose='render' AND (StepId LIKE '%:step:10:%' OR StepId LIKE '%:step:14:%' OR StepId LIKE '%:step:27:%' OR StepId LIKE '%:step:28:%') ORDER BY StepId, CreatedUtc;
