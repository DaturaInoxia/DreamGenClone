SELECT s.Name AS Scenario,
       json_extract(s.PayloadJson, '$.Setting.TimeFrame') AS TimeFrame,
       json_array_length(json_extract(s.PayloadJson, '$.Locations')) AS LocationCount,
       (SELECT group_concat(json_extract(l.value, '$.Name'), ' | ') FROM json_each(s.PayloadJson, '$.Locations') l) AS LocationNames,
       substr(json_extract(s.PayloadJson, '$.Plot.Description'), 1, 300) AS PlotHead,
       json_extract(s.PayloadJson, '$.Plot.Goals') AS Goals,
       json_extract(s.PayloadJson, '$.Plot.Conflicts') AS Conflicts,
       json_extract(s.PayloadJson, '$.Setting.WorldRules') AS WorldRules
FROM Scenarios s
ORDER BY s.Name
