-- Legacy RolePlayV2 adaptive state for this session, if any. {{id}} = session GUID.
SELECT SessionId, WillingnessToCheat, CurrentEncounterNumber, InteractionsInCurrentEncounter, IsEncounterActive
FROM RolePlayV2AdaptiveStates
WHERE SessionId = '{{id}}';
