-- Render prompts for the selected steps of one session (edit the StepId LIKE list).
-- Use to review what the writer was told about the watcher/pair knowledge at those beats.
SELECT StepId, Role, RequestJson
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND Purpose = 'render'
  AND (StepId LIKE '%:step:6:%' OR StepId LIKE '%:step:7:%' OR StepId LIKE '%:step:8:%'
       OR StepId LIKE '%:step:9:%' OR StepId LIKE '%:step:10:%' OR StepId LIKE '%:step:11:%')
ORDER BY StepId, CreatedUtc;
