-- Failed or non-committed step attempts for a session (all steps).
SELECT StepIndex, Attempt, Status, Kind, StoryletId, ErrorCode FROM DramaSteps WHERE SessionId='{{id}}' AND Status <> 'Committed' ORDER BY StepIndex, Attempt;
