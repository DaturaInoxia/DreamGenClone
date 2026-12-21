SELECT EntryId, Version, Scope, Status, Origin, PayloadHash,
       json_extract(PayloadJson, '$.id') AS SetupId,
       json_extract(PayloadJson, '$.title') AS SetupTitle,
       json_extract(PayloadJson, '$.maxOtherMen') AS MaxOtherMen,
       json_extract(PayloadJson, '$.cast') AS Cast,
       json_extract(PayloadJson, '$.pairs') AS Pairs,
       json_extract(PayloadJson, '$.couples') AS Couples,
       json_extract(PayloadJson, '$.boundaryRuleIds') AS BoundaryRuleIds,
       json_extract(PayloadJson, '$.tendencies') AS Tendencies,
       json_extract(PayloadJson, '$.durationIntent') AS DurationIntent,
       json_extract(PayloadJson, '$.arrangement') AS Arrangement
FROM DramaCatalogEntries
WHERE Kind = 'ScenarioSetup'
  AND EntryId = '{{id}}'
  AND Version = {{version}}
  AND Status = 'Active'
  AND Origin = 'Operator';
