-- One-off: the Party scenario's Characters[] authored Description/TemplateId per character.
SELECT
    c.value ->> '$.Id'           AS CharacterId,
    c.value ->> '$.Name'         AS Name,
    c.value ->> '$.TemplateId'   AS TemplateId,
    c.value ->> '$.Description'  AS Description
FROM Scenarios s, json_each(s.PayloadJson, '$.Characters') c
WHERE s.Id = (SELECT Id FROM Scenarios WHERE PayloadJson LIKE '%Party%' LIMIT 1)
   OR s.Name LIKE '%Party%';