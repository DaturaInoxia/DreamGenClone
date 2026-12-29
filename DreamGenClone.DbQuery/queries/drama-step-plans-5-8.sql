-- Full PlanJson for steps 5-8 of a session (routing analysis).
-- {{id}} = Drama session GUID.
SELECT '=== step ' || s.StepIndex || ' ===' || char(10) || s.PlanJson
FROM DramaSteps s
WHERE s.SessionId = '{{id}}' AND s.Attempt = 1 AND s.StepIndex IN (5,6,7,8)
ORDER BY s.StepIndex;