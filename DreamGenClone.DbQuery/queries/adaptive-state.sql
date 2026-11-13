SELECT CurrentPhase, TurnCountInPhase, ActiveScenarioId, CycleIndex, CurrentEncounterNumber, GlobalEncounterCount, TurnsInCurrentEncounter, CurrentTimeSkipPhase, TimeSkipPending, TurnsSinceCommitment
FROM RolePlayV2AdaptiveStates
WHERE SessionId = '{{id}}';