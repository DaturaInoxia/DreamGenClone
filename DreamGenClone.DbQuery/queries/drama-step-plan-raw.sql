-- Full PlanJson for one step of a session.
-- {{id}} = Drama session GUID; {{step}} = step index.
SELECT PlanJson FROM DramaSteps
WHERE SessionId = '{{id}}' AND Attempt = 1 AND StepIndex = {{step}};