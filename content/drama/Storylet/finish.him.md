---
kind: Storylet
entryId: finish.him
scope: Global
title: finish.him (the ending — his orgasm, staged from the finishing-move catalog)
---

## Description
THE ENDING BEAT (2026-11-30). This is not one of a dozen per-act finish variants: it is the single beat in which his
orgasm happens, and the engine stages it from the `finish-locations` catalog — the move (where it lands), his `control`
register, her `receptivity`, and her facial state. The act family is read from the act in progress, and the move's own
`Acts:` field decides which landings are possible after it.

The beat carries no `place`: the orchestrator writes the `finish` fact from the selected move
(`place`, `facial`, `swallow`, `willingness`, `control`, `receptivity`), so the counter rotation the old per-act beats
carried is gone. A hard limit of hers can never be overridden; a soft limit or a submission move is offered only past the
dominance line, and then the fact records `willingness: 'comply'`.

## Source
- generated: FINISH-LOCATIONS-IS-THE-FINISH (2026-11-30) (operator: "I though finish-locations was implemented … implementation went sideways")
- corpus: content/drama/Vocabulary/finish-locations.md#payload (the move catalog this beat renders)
- corpus: content/drama/Vocabulary/finish-control.md#payload (the control register)
- corpus: content/drama/Vocabulary/finish-receptivity.md#payload (her register)
- corpus: content/drama/Vocabulary/finish-facial.md#payload (her face at the landing)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal \u003E= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and unobservable(wife, other) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number}))) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027advance-refused\u0027, {a: wife, b: other, scene: world.scene.number}))) and (count(fact(\u0027finish\u0027, {a: other})) == 0 or beats_since(fact(\u0027finish\u0027, {a: other}), none: 9999) >= clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8))","interest":"clamp(30 \u002B 26 * (agent(other).affect.arousal / 100) \u002B 10 * (agent(wife).affect.arousal / 100) \u002B 8, 0, 100)","duration":{"min":3,"max":12},"tempo":"tempo.steady","gap":{"min":0,"max":0},"exclusivePair":true,"intensityBand":{"min":2,"max":5},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["finish","finish-him","finish-renderer","agenda:intimacy"],"checks":[],"effects":["add(agent(other).affect.arousal, 4)","add(agent(other).affect.tension, 2)","add(agent(wife).affect.arousal, 6)","add(agent(wife).affect.tension, 3)","set(agent(other).memory.lastFinishIntensity, 30)"],"mechanics":{"hands":"his hand finishing what the act started","body":"whatever part of her the act left bare, close enough to spill on","sound":"his breath going short and the small sound at the end","response":"he comes where the move puts it, and she feels it land","pacing":"the last few strokes of the act, quickening","stopHint":"after he has finished, no further act"},"contract":{"mustInclude":["The act that was in progress reaches its end: he comes, and it lands where the beat's own finishing line says.","She is a willing participant \u2014 or, when the beat says he took it, she yields to it.","The beat ends on this act, not on the next one: one act per beat."],"mustNot":["a fade to black or a cut away before the finish is on the page","a new act starting in this beat"],"stopCondition":"the finish is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":14,"betrayalWhat":"he finishes with her"}
```
