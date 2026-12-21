SELECT s.DefinitionId, s.StateCode, s.Label, s.IsInitial, s.IsTerminal, s.SortOrder
FROM RPThemeMachineStates s
ORDER BY s.DefinitionId, s.SortOrder;