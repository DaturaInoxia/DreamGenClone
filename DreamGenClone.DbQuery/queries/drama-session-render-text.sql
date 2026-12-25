-- Render responses for selected steps of one session (edit the StepId LIKE list).
-- Use to review whether the rendered prose has the pair acknowledging the concealed watcher.
SELECT StepId, Role, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND Purpose = 'render'
  AND (StepId LIKE '%:step:6:%' OR StepId LIKE '%:step:7:%' OR StepId LIKE '%:step:8:%'
       OR StepId LIKE '%:step:9:%' OR StepId LIKE '%:step:10:%' OR StepId LIKE '%:step:11:%'
       OR StepId LIKE '%:step:21:%')
ORDER BY StepId, CreatedUtc;
