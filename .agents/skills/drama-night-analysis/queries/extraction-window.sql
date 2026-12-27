-- Primary extraction responses for a beat window (steps 5-8 by default) to see how a fact was filed.
-- {{id}} = Drama session GUID. Edit the StepId LIKE list for another window.
SELECT StepId, Role, Purpose, Attempt, substr(ResponseText, 1, 4000) AS responseHead
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND (StepId LIKE '%:step:5:%' OR StepId LIKE '%:step:6:%' OR StepId LIKE '%:step:7:%' OR StepId LIKE '%:step:8:%')
  AND Purpose = 'extraction'
ORDER BY CreatedUtc;
