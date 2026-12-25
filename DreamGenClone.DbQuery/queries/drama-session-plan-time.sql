-- Step time (source/elapsed/band) for selected steps.
SELECT StepIndex, json_extract(PlanJson,'$.time') AS timeJson, json_extract(PlanJson,'$.storyletId') AS storyletId FROM DramaSteps WHERE SessionId='{{id}}' AND Attempt=1 AND StepIndex BETWEEN 3 AND 12 ORDER BY StepIndex;
