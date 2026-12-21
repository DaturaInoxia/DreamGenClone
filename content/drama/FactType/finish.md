---
kind: FactType
entryId: finish
scope: Global
title: The event of a finish
---

## Description
One character reaches orgasm and the prose shows it landing. `a` is the one who finishes and `b` is the partner (and the landing's recipient); the place and the act are required because aftermath, arcs and the analysers read them (FINISH-SYSTEM-DESIGN A.3, B.2).

## Source
- generated: FINISH-SYSTEM-DESIGN.md (B.2 finish)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"place","type":"Text","required":true},{"name":"act","type":"Text","required":true},{"name":"control","type":"Text","required":false},{"name":"receptivity","type":"Text","required":false},{"name":"face","type":"Text","required":false},{"name":"swallow","type":"Text","required":false},{"name":"volume","type":"Number","required":false},{"name":"herRegister","type":"Text","required":false},{"name":"scene","type":"Number","required":false},{"name":"position","type":"Text","required":false},{"name":"day","type":"Number","required":false},{"name":"intensity","type":"Number","required":false},{"name":"tier","type":"Text","required":false},{"name":"type","type":"Text","required":false},{"name":"willingness","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":true,"extractionHint":"A character reaches orgasm and the prose shows it landing. a is the one who finishes, b is the partner. place is where it went (a finish-locations value for his, a finish-her-locations value for hers), act is the act family. One finish per beat: not arousal without release, not a second time. Do not invite willingness, tier, intensity, type, herRegister, position, control, receptivity, scene, day or volume from the prose: the plan decides those and the engine stamps the scene. If the prose names orgasm, cum-on-face, sexual-release, wife-orgasm or encounter-completed, fold it into THIS fact\u0027s args instead of committing the alias."}
```
