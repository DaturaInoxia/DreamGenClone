-- One-off: the session's scenario name and its Characters[] authored material.
SELECT s.Name AS ScenarioName,
       c.value ->> '$.Id'          AS CharacterId,
       c.value ->> '$.Name'        AS Name,
       c.value ->> '$.Role'        AS Role,
       c.value ->> '$.TemplateId'  AS TemplateId,
       c.value ->> '$.Description' AS Description
FROM Scenarios s, json_each(s.PayloadJson, '$.Characters') c
WHERE s.Id = '{{id}}';