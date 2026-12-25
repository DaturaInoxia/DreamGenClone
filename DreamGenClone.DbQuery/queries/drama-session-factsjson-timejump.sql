-- Steps whose FactJson/DeltasJson/RendersJson mention a fact type (temporary analysis).
SELECT StepIndex, Attempt, Status FROM DramaSteps WHERE SessionId='{{id}}' AND (FactsJson LIKE '%time-jump%' OR DeltasJson LIKE '%time-jump%' OR RendersJson LIKE '%time-jump%' OR FailureJson LIKE '%time-jump%');
