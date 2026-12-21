SELECT c.EntryId AS ScenarioEntryId, c.Version, c.Scope,
       json_extract(j.value, '$.agentId') AS AgentId,
       json_extract(j.value, '$.displayName') AS DisplayName,
       json_extract(j.value, '$.role') AS Role,
       json_extract(j.value, '$.principal') AS Principal,
       json_extract(j.value, '$.characterDefinitionId') AS CharacterDefinitionId
FROM DramaCatalogEntries c,
     json_each(c.PayloadJson, '$.cast') j
WHERE c.Kind = 'ScenarioSetup'
  AND c.EntryId = '{{id}}'
  AND c.Version = {{version}}
  AND c.Status = 'Active'
  AND c.Origin = 'Operator'
ORDER BY j.key;
