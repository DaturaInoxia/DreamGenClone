SELECT substr(json_extract(RendersJson, '$.scene'), 1, 5000) AS Scene
FROM DramaSteps
WHERE SessionId = '83105d9b-7444-428d-9ee9-f9b8bb822d2e' AND StepIndex = 10 AND Attempt = 1;
