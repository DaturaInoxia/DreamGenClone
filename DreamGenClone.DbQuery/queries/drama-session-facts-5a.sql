-- All intimacy-step facts with code 5a ({{id}} = session GUID).
SELECT StepIndex, Provenance, ArgsJson FROM DramaFacts WHERE SessionId = '{{id}}' AND FactTypeId IN ('intimacy-step','intimacy-attempt') AND ArgsJson LIKE '%5a%' ORDER BY StepIndex;
