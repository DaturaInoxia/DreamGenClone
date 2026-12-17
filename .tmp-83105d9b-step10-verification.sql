SELECT s.StepIndex, substr(s.VerificationJson, 1, 5000) AS Verification
FROM DramaSteps s
WHERE s.SessionId = '83105d9b-7444-428d-9ee9-f9b8bb822d2e'
  AND s.StepIndex = 10 AND s.Attempt = 1;
