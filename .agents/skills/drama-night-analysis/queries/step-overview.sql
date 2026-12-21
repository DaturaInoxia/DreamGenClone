-- Every step of a session, oldest first. Lengths tell you where the JSON is thick.
SELECT StepIndex,
       Attempt,
       Status,
       Kind,
       ClockStart,
       ClockEnd,
       length(PlanJson)         AS PlanLen,
       length(RendersJson)      AS RenderLen,
       length(VerificationJson) AS VerLen,
       length(EligibilityJson)  AS EligLen
FROM DramaSteps
WHERE SessionId = '{{id}}'
ORDER BY StepIndex, Attempt;
