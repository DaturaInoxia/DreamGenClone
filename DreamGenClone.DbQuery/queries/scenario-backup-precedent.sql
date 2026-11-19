-- Precedent for the reversible backup: what the earlier repair put in _ScenarioBackup.
SELECT Id, Name, length(PayloadJson) AS PayloadLength, substr(PayloadJson, 1, 300) AS PayloadHead, UpdatedUtc
FROM _ScenarioBackup
ORDER BY UpdatedUtc;
