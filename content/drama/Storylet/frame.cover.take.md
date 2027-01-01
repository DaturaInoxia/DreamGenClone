---
kind: Storylet
entryId: frame.cover.take
scope: Global
title: Take cover
---

## Description
S3 frame beat: Take cover. The pair get under one cover; dyad.concealment rises and a cover-change records it.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame.* (S3) frame.cover.take)
- decision: D-601 (2026-12-29: removed brainstorming cover menu from contract; engine resolves the concrete CoverZone via FacadeTakeCoverClause and stamps kind/zoneId/scope at commit)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and count(fact('scene-open', {a: wife, b: other})) > count(fact('scene-close', {a: wife, b: other})) and dyad(wife, other).concealment <= 33 and (not unobservable(wife, other) or location(wife).privacy <= 45)","interest":"clamp(6 + 14 * (1 - location(wife).privacy / 100) + 12 * ((100 - dyad(wife, other).concealment) / 100), 0, 40)","tags":["content:frame","agenda:frame","observable:public-exchange","witness:public-surface"],"checks":[],"effects":["fact('cover', {a: wife, b: other, kind: 'table'}, channel: 'Private')","fact('cover-change', {a: wife, b: other, to: 'table', how: 'taken', scene: world.scene.number}, channel: 'Public')","set(dyad(wife, other).concealment, 50)","add(agent(wife).affect.thrill, 6)","add(agent(other).affect.thrill, 4)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["They settle under the cover without drawing attention; the other people in the room stay on the page going on with the room. Her husband, if present, stays on the page too, and his attention is the resolved witness outcome for this beat, not a hardcoded unawareness."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them","inventing a different hiding spot or leaving the room once at the named cover"],"stopCondition":"Stop once both of them are settled at the named cover spot and the room has gone on without noticing.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
