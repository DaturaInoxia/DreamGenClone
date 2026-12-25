-- All Drama facts of a session, oldest first, with the step clock and channel.
SELECT StepIndex,
       FactTypeId,
       ArgsJson,
       Provenance,
       Channel,
       ClockMinute,
       IsMilestone
FROM DramaFacts
WHERE SessionId = '{{id}}'
ORDER BY StepIndex, ClockMinute, FactTypeId, ArgsJson;
