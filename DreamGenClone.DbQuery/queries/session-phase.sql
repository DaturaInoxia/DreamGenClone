SELECT OccurredUtc, FromPhase, ToPhase, TriggerType, ReasonCode
FROM RolePlayV2PhaseTransitions
WHERE SessionId = '{{id}}'
ORDER BY OccurredUtc;