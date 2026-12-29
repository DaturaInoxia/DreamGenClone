-- Step 30 plan contract and brief ({{id}} = session GUID).
SELECT StepIndex, Attempt, json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.positions[0].contract.mustInclude') AS mustInclude,
       json_extract(PlanJson, '$.positions[0].contract.mustNot') AS mustNot,
       json_extract(PlanJson, '$.positions[0].contract.stopCondition') AS stopCondition
FROM DramaSteps WHERE SessionId = '{{id}}' AND StepIndex = 30;
