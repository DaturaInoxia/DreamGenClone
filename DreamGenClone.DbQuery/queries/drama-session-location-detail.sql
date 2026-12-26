-- The resolved scenario location definitions for a session (privacy/risk/adjacency/surfaces), for checking that an
-- anticipated camera target is an authored encounter place. Filter to one id by editing the predicate or pass an id.
SELECT json_extract(l.value, '$.id') AS Id,
       json_extract(l.value, '$.label') AS Label,
       json_extract(l.value, '$.privacy') AS Privacy,
       json_extract(l.value, '$.encounterRisk') AS EncounterRisk,
       json_extract(l.value, '$.adjacent') AS Adjacent,
       json_type(l.value, '$.surfaces') AS SurfacesType,
       json_extract(l.value, '$.surfaces') AS Surfaces
FROM DramaSessions,
     json_each(json_extract(ResolvedSetupJson, '$.locations')) l
WHERE SessionId = '{{id}}'
  AND json_extract(l.value, '$.id') IN ('garden', 'living-room');
