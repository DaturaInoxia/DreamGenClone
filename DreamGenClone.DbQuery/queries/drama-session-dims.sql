-- Principal agent state dimensions at every committed step, for the session's arc and gate checks.
SELECT s.StepIndex,
       json_extract(a.value, '$.displayName') AS agent,
       json_extract(a.value, '$.role') AS role,
       json_extract(a.value, '$.locationId') AS location,
       round(json_extract(a.value, '$.dims."affect.arousal"'), 2) AS arousal,
       round(json_extract(a.value, '$.dims."affect.guilt"'), 2) AS guilt,
       round(json_extract(a.value, '$.dims."affect.tension"'), 2) AS tension,
       round(json_extract(a.value, '$.dims."affect.thrill"'), 2) AS thrill,
       round(json_extract(a.value, '$.dims."disposition.boundaryFirmness"'), 2) AS boundary,
       round(json_extract(a.value, '$.dims."disposition.conscience"'), 2) AS conscience,
       round(json_extract(a.value, '$.dims."sex.libido"'), 2) AS libido,
       round(json_extract(a.value, '$.dims."betrayalGravity"'), 2) AS betrayalGravity,
       round(json_extract(a.value, '$.dims."memory.lastFinishIntensity"'), 2) AS lastFinish
FROM DramaStateSnapshots s,
     json_each(s.StateJson, '$.agents') a
WHERE s.SessionId = '{{id}}'
  AND json_extract(a.value, '$.principal') = 1
ORDER BY s.StepIndex, json_extract(a.value, '$.role');
