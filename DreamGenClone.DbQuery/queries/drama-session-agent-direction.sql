-- Raw agentDirection JSON for one step.
SELECT StepIndex, json_extract(PlanJson,'$.agentDirection') AS agentDirection FROM DramaSteps WHERE SessionId='{{id}}' AND Attempt=1 AND StepIndex = 24;


