SELECT s.StepIndex AS step, json_extract(s.PlanJson,'$.advanceResponse') AS ar FROM DramaSteps s WHERE s.SessionId='b1f653e0-3b62-4c51-8633-1aceb84ec2b1' AND s.StepIndex IN (4,6,9);
