-- Committed facts of a selected type in one session (temporary analysis).
SELECT StepIndex, FactTypeId, Provenance, Channel, ArgsJson FROM DramaFacts WHERE SessionId='{{id}}' AND FactTypeId='time-jump' ORDER BY StepIndex;
