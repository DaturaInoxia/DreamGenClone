-- Beliefs held by every agent in a Drama session, with step, confidence and pretence.
-- Use to review what the wife and the other man actually know (e.g. whether the concealed watcher is in their beliefs).
SELECT StepIndex, HolderId, PropositionKey, BelievedValue, Confidence, Level, AboutAgentId, Pretence
FROM DramaBeliefs
WHERE SessionId = '{{id}}'
ORDER BY StepIndex, HolderId, PropositionKey;
