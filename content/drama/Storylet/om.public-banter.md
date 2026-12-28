---
kind: Storylet
entryId: om.public-banter
scope: Global
title: Exchange a line in the open room
---

## Description
A directed, deniable public exchange between the other man and the wife — a remark with a second meaning and her audible answer — played in the open room where her husband may see or hear it along the room's sightlines or sound path. No physical contact is required.

## Source
- generated: D-592 (2026-12-27, observable public exchange for discovery grounding)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention >= 0","strength":"agent(other).sex.libido"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife)","interest":"clamp(4 + 7 * (agent(other).sex.libido / 100) + 6 * (agent(other).sex.sexualConfidence / 100) + 5 * (agent(other).disposition.assertiveness / 100) + 5 * (agent(other).affect.arousal / 100) + 4 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) + 2 * (agent(other).drive.pursuit / 100) + 3 * (dyad(other, wife).access / 100), 0, 31)","duration":{"min":8,"max":20},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om","content:flirt","observable:public-exchange"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp(0.5 + 0.8 * ((0.45 * (agent(wife).sex.libido / 100) + 0.35 * (agent(wife).affect.arousal / 100) + 0.20 * (dyad(wife, other).attraction / 100)) - (0.40 * (agent(wife).disposition.conscience / 100) + 0.35 * (agent(wife).disposition.boundaryFirmness / 100) + 0.25 * (agent(wife).affect.guilt / 100))), 0.05, 0.95)","outcomes":[{"id":"lands","effects":["fact('courted', {a: other, b: wife, what: 'public-exchange'}, channel: 'Public')","add(agent(other).affect.confidence, 3)","add(agent(wife).affect.thrill, 3)"],"contract":{"mustInclude":["He aims ONE deniable remark at her across the open room, and she answers him back in her own words so the exchange hangs between them in public view. Both his line and her answer are on the page. It is deniable enough to pass for banter, yet clear enough to read as interest."],"mustNot":["a proposition or an explicit ask","anyone touching anyone","any sexual act"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact('advance-refused', {a: other, b: wife, beat: 'agenda:pursue'}, channel: 'Private')","add(agent(other).affect.confidence, -3)"],"contract":{"mustInclude":["He aims a deniable remark at her in the open room and she answers it flatly as if it meant nothing at all, closing the opening."],"mustNot":["a proposition or an explicit ask","anyone touching anyone"]},"endsEncounter":false}]}],"effects":["fact('advance-started', {a: other, b: wife, kind: 'overture', beat: 'om.public-banter'}, channel: 'Private')"],"contract":{"mustInclude":["The other man aims a deniable public remark at her in the shared room and the page shows her answer to him."],"mustNot":["[hard] a stranger watching","anyone touching anyone"],"stopCondition":"Stop once his line and her answer have landed.","covertActions":[],"mustIncludeByRung":null}}
```
