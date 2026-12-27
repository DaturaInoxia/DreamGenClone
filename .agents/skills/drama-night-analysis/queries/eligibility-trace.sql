-- Eligibility trace for approach/act candidates across a session, with the raw candidate head.
-- {{id}} = Drama session GUID. Use to see whether an other man's acts were eligible or which clause failed.
SELECT s.StepIndex,
       json_extract(c.value, '$.storyletId') AS storyletId,
       json_extract(c.value, '$.eligible') AS eligible,
       json_extract(c.value, '$.failed') AS failed,
       json_extract(c.value, '$.failedClauses') AS failedClauses,
       ROUND(CAST(json_extract(c.value, '$.interest') AS REAL), 3) AS interest,
       ROUND(CAST(json_extract(c.value, '$.salience') AS REAL), 3) AS salience,
       substr(CAST(c.value AS TEXT), 1, 400) AS candidateHead
FROM DramaSteps s,
     json_each(json_extract(s.EligibilityJson, '$.candidates')) c
WHERE s.SessionId = '{{id}}'
  AND s.Attempt = 1
  AND (json_extract(c.value, '$.storyletId') LIKE 'act.%'
    OR json_extract(c.value, '$.storyletId') LIKE 'om.%'
    OR json_extract(c.value, '$.storyletId') LIKE 'rival.%'
    OR json_extract(c.value, '$.storyletId') LIKE 'compete.%')
ORDER BY s.StepIndex, storyletId;
