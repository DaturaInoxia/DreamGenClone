---
kind: FactType
entryId: advance-started
scope: Global
title: The other man's own overture after a display
---

## Description
D-508: the other man's own non-contact move after he has answered the wife's display. `a` is the other man, `b` the wife,
`kind` is `overture` (flirt/leading question) or `formal` (proposition), and `beat` is the storylet he selected. A
`display-answered how:'taken'` does NOT complete the pair's advance and this fact is what discharges the response he
owes: he must make his own move before physical contact can open. It records initiative, never the wife's consent; the
subsequent act still requires its own target-state acceptance. Engine-authored only, never extracted from prose.

## Source
- generated: D-508 (operator ruling 2026-12-19: a taken display leaves Dean owing his own response)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"kind","type":"Text","required":true},{"name":"beat","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The selected om.flirt/om.leading-question/om.proposition storylet writes it on the Private channel."}
```
