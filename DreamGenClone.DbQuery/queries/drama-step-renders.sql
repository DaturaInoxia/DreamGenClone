-- Renders for one Drama step attempt ({{id}} = StepId).
SELECT StepId, Attempt, RendersJson
FROM DramaSteps
WHERE StepId = '{{id}}';