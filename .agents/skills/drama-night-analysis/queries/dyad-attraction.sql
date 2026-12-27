-- Dyad runtime vectors (attraction, trust, access, concealment, etc.) at selected steps.
-- {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(d.value, '$.a') AS a,
       json_extract(d.value, '$.b') AS b,
       json_extract(d.value, '$.originTypeId') AS origin,
       substr(CAST(json_extract(d.value, '$.dims') AS TEXT), 1, 500) AS dims
FROM DramaStateSnapshots s,
     json_each(json_extract(s.StateJson, '$.dyads')) d
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex IN (0, 5, 6, 7, 8, 19, 20, 21, 22)
ORDER BY s.StepIndex, a, b;
