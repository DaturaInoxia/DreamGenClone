-- Plan, renders and input JSON for one Drama step attempt ({{id}} = StepId).
SELECT StepId, PlanJson, RendersJson, InputJson
FROM DramaSteps
WHERE StepId = '{{id}}';