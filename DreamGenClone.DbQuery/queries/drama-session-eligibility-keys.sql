-- Distinct top-level EligibilityJson and DrawsJson keys for one Drama session. {{id}} = Drama session GUID.
SELECT 'eligibility' AS source, j.key AS JsonKey
FROM DramaSteps s, json_each(s.EligibilityJson) j
WHERE s.SessionId = '{{id}}'
UNION
SELECT 'draws' AS source, j.key AS JsonKey
FROM DramaSteps s, json_each(s.DrawsJson) j
WHERE s.SessionId = '{{id}}'
ORDER BY source, JsonKey;
