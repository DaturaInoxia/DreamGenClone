-- D-603: committed facts for steps 10-14 of a session ({{id}} = session GUID), to see what the
-- finish/residue state already records and on which channel it is visible.
SELECT StepIndex, FactTypeId, Channel, ArgsJson, Provenance
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 10 AND 14
ORDER BY StepIndex, FactTypeId, ArgsJson;
