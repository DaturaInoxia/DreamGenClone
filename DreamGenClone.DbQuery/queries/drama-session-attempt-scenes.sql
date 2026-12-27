-- The scene page text of each attempt in the selected step window (edit StepIndex window; {{id}} = session GUID).
SELECT StepIndex,
       Attempt,
       Status,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(RendersJson, '$.scene') AS scene
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 8 AND 10
  AND RendersJson IS NOT NULL
ORDER BY StepIndex, Attempt;
