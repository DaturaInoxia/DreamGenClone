SELECT c.EntryId AS ScenarioEntryId, c.Version,
       json_extract(j.value, '$.a') AS A,
       json_extract(j.value, '$.b') AS B,
       json_extract(j.value, '$.originTypeId') AS OriginTypeId
FROM DramaCatalogEntries c,
     json_each(c.PayloadJson, '$.pairs') j
WHERE c.Kind = 'ScenarioSetup'
  AND c.EntryId = '{{id}}'
  AND c.Version = {{version}}
  AND c.Status = 'Active'
  AND c.Origin = 'Operator'
ORDER BY j.key;
