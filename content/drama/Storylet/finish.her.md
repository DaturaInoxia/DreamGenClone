---
kind: Storylet
entryId: finish.her
scope: Global
title: finish.her (the ending — her orgasm, staged from finish-her-locations)
---

## Description
THE ENDING BEAT FOR HER (2026-11-30). The single beat in which she comes, staged from `finish-her-locations` — the move
(his fingers, her own hand, his thigh, his mouth, on his face, inside her) — with her register from
`finish-her-registers`. Like `finish.him` it carries no place: the orchestrator writes the `finish` fact (`a: wife`) from the
selected move.

Her ending does **not** close the encounter — only his does. A scene may stage hers and carry on to his.

## Source
- generated: FINISH-LOCATIONS-IS-THE-FINISH (2026-11-30)
- corpus: content/drama/Vocabulary/finish-her-locations.md#payload (the move catalog this beat renders)
- corpus: content/drama/Vocabulary/finish-her-registers.md#payload (her register)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal \u003E= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and unobservable(wife, other) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027advance-refused\u0027, {a: wife, b: other, scene: world.scene.number}))) and (count(fact(\u0027finish\u0027, {a: wife})) == 0 or beats_since(fact(\u0027finish\u0027, {a: wife}), none: 9999) >= 2)","interest":"clamp(30 \u002B 30 * (agent(wife).affect.arousal / 100) \u002B 10 * (agent(wife).affect.thrill / 100) \u002B 6, 0, 100)","duration":{"min":3,"max":12},"tempo":"tempo.steady","gap":{"min":0,"max":0},"exclusivePair":true,"intensityBand":{"min":2,"max":5},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["finish","finish-her","finish-renderer","agenda:intimacy"],"checks":[],"effects":["add(agent(wife).affect.arousal, 4)","add(agent(wife).affect.thrill, 4)","add(agent(other).affect.arousal, 5)","add(agent(other).affect.tension, 3)","set(agent(wife).memory.lastFinishIntensity, 30)"],"mechanics":{"hands":"his hand, hers, or his mouth finishing what the act started","body":"whatever the act has left her open to","sound":"her voice going thin and then breaking","response":"she comes where the move puts her, and he feels it","pacing":"the last few strokes of the act, quickening","stopHint":"after she has finished, the act ends; he may not have"},"contract":{"mustInclude":["The act that was in progress reaches her end: she comes, in the way the beat's own finishing line says.","She is a willing participant \u2014 this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat."],"mustNot":["a fade to black or a cut away before the finish is on the page","a new act starting in this beat"],"stopCondition":"her finish is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":12,"betrayalWhat":"she comes with him"}
```
