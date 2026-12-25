-- State snapshots before/after the private encounter (steps 22 and 34) for c52586d4. {{id}} = Drama session GUID.
SELECT StepIndex, StateJson
FROM DramaStateSnapshots
WHERE SessionId = '{{id}}' AND StepIndex IN (22, 34)
ORDER BY StepIndex;
