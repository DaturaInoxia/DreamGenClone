-- Encounter, scene, finish and watcher facts for one Drama session, oldest first. {{id}} = Drama session GUID.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('encounter-frame','scene-open','scene-close','intimacy-step','finish','finish-resolved','cover','cover-change','concealed','watched','watcher-returned','advance-answered','displayed','display-answered','discovered','near-discovery','moved','arrived','scene-beat','thread-start','thread-resolve','borderline-asserted','boundary-asserted','advance-refused')
ORDER BY StepIndex, FactTypeId, ArgsJson;
