SELECT t.DefinitionId, t.FromStateCode, t.ToStateCode, t.Priority, t.TriggerType, t.GateConfigJson, t.BlockReasonCode
FROM RPThemeMachineTransitions t
ORDER BY t.DefinitionId, t.FromStateCode, t.Priority;