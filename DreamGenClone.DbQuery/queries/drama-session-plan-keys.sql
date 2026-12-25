-- Distinct top-level PlanJson keys for one Drama session. {{id}} = Drama session GUID.
SELECT DISTINCT j.key AS PlanKey
FROM DramaSteps s, json_each(s.PlanJson) j
WHERE s.SessionId = '{{id}}'
ORDER BY j.key;
