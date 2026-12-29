-- Eligibility of the watcher follow around the relocation (steps 9-13). {{id}} = session GUID.
SELECT StepIndex,
       json_extract(EligibilityJson, '$.drawn') AS drawn,
       (SELECT value FROM json_each(EligibilityJson, '$.candidates')
         WHERE json_extract(value, '$.storyletId') = 'conceal.watcher.follow') AS followRow
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex IN (9, 10, 11, 12, 13) AND Attempt = 1
ORDER BY StepIndex;