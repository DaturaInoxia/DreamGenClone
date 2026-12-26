-- Encounter/scene lifecycle facts for session 827f0dcc ({{id}} = session GUID), oldest first.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('scene-open','scene-close','encounter-frame','advance-answered','advance-started','intimacy-step','finish','finish-resolved','displayed','display-answered','cover','cover-change','husband-stance','discerned','near-discovery')
ORDER BY StepIndex, FactTypeId, ArgsJson;
