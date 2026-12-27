-- Principal agent dims (arousal, boundary, conscience, pursuit, assertiveness, self-regard, libido) in a beat window.
-- {{id}} = Drama session GUID. Edit the StepIndex IN list for another window.
SELECT s.StepIndex,
       json_extract(a.value, '$.displayName') AS agent,
       json_extract(a.value, '$.role') AS role,
       round(json_extract(a.value, '$.dims."affect.arousal"'), 2) AS arousal,
       round(json_extract(a.value, '$.dims."affect.tension"'), 2) AS tension,
       round(json_extract(a.value, '$.dims."affect.thrill"'), 2) AS thrill,
       round(json_extract(a.value, '$.dims."disposition.boundaryFirmness"'), 2) AS boundary,
       round(json_extract(a.value, '$.dims."disposition.conscience"'), 2) AS conscience,
       round(json_extract(a.value, '$.dims."drive.pursuit"'), 2) AS pursuit,
       round(json_extract(a.value, '$.dims."disposition.assertiveness"'), 2) AS assertiveness,
       round(json_extract(a.value, '$.dims."disposition.selfRegard"'), 2) AS selfRegard,
       round(json_extract(a.value, '$.dims."sex.libido"'), 2) AS libido
FROM DramaStateSnapshots s,
     json_each(s.StateJson, '$.agents') a
WHERE s.SessionId = '{{id}}'
  AND json_extract(a.value, '$.principal') = 1
  AND s.StepIndex IN (0, 5, 6, 7, 8, 19, 20, 21, 22)
ORDER BY s.StepIndex, json_extract(a.value, '$.role'), agent;
