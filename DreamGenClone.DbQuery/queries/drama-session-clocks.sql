-- Step clocks and played storylet for a session.
SELECT StepIndex, json_extract(PlanJson,'$.clockStart') AS clockStart, json_extract(PlanJson,'$.clockEnd') AS clockEnd, json_extract(PlanJson,'$.storyletId') AS storyletId FROM DramaSteps WHERE SessionId='{{id}}' AND Attempt=1 AND StepIndex BETWEEN 3 AND 19 ORDER BY StepIndex;
