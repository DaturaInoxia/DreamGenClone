SELECT s.Name AS Scenario,
       json_extract(c.value, '$.Name') AS CharacterName,
       json_extract(c.value, '$.Role') AS Role,
       json_extract(c.value, '$.Gender') AS Gender,
       json_extract(c.value, '$.BaseStats') AS BaseStats,
       substr(json_extract(c.value, '$.Description'), 1, 220) AS DescriptionHead
FROM Scenarios s, json_each(s.PayloadJson, '$.Characters') c
ORDER BY s.Name, Role, CharacterName
