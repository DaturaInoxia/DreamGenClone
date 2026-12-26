-- Concealment facts (concealed/cover) for session 827f0dcc ({{id}} = session GUID), oldest first.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('concealed','cover','cover-change')
ORDER BY StepIndex, FactTypeId;
