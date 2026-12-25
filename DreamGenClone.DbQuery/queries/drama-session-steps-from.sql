-- All step rows at/after a selected index (edit the literal) with their status and any error text.
SELECT StepIndex, Attempt, Status, Kind, length(PlanJson) AS PlanLen FROM DramaSteps WHERE SessionId='{{id}}' AND StepIndex >= 26 ORDER BY StepIndex, Attempt;
