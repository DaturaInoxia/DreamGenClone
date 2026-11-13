SELECT d.ThemeId, d.MachineKey, d.Version, d.DefinitionId,
       (SELECT COUNT(*) FROM RPThemeMachineStates s WHERE s.DefinitionId = d.DefinitionId) AS StateCount,
       (SELECT COUNT(*) FROM RPThemeMachineTransitions t WHERE t.DefinitionId = d.DefinitionId) AS TransitionCount
FROM RPThemeMachineDefinitions d
ORDER BY d.ThemeId, d.MachineKey, d.Version DESC;