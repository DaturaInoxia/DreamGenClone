---
kind: Storylet
entryId: finish.him
scope: Global
title: finish.him (the ending â€” his orgasm, staged from the finishing-move catalog)
---

## Description
THE ENDING BEAT (2026-11-30). This is not one of a dozen per-act finish variants: it is the single beat in which his
orgasm happens, and the engine stages it from the `finish-locations` catalog â€” the move (where it lands), his `control`
register, her `receptivity`, and her facial state. The act family is read from the act in progress, and the move's own
`Acts:` field decides which landings are possible after it.

The beat carries no `place`: the orchestrator writes the `finish` fact from the selected move
(`place`, `facial`, `swallow`, `willingness`, `control`, `receptivity`), so the counter rotation the old per-act beats
carried is gone. A hard limit of hers can never be overridden; a soft limit or a submission move is offered only past the
dominance line, and then the fact records `willingness: 'comply'`.

On Hand is the handjob's release, not a landing spot: she is already holding him and her hand is what brings him off, and the cum ends up in her hand as a consequence. She can still ask for it and talk dirty, but not as a target he pulls out to.

## Source
- generated: FINISH-LOCATIONS-IS-THE-FINISH (2026-11-30) (operator: "I though finish-locations was implemented â€¦ implementation went sideways")
- corpus: content/drama/Vocabulary/finish-locations.md#payload (the move catalog this beat renders)
- corpus: content/drama/Vocabulary/finish-control.md#payload (the control register)
- corpus: content/drama/Vocabulary/finish-receptivity.md#payload (her register)
- corpus: content/drama/Vocabulary/finish-facial.md#payload (her face at the landing)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and finish_unobservable(wife, other) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number}))) and (count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other})) or not exists(fact('advance-refused', {a: wife, b: other, scene: world.scene.number}))) and (count(fact('finish', {a: other})) == 0 or beats_since(fact('finish', {a: other}), none: 9999) >= clamp(9 - 0.07 * agent(other).sex.recovery, 2, 8))","interest":"clamp(30 + 26 * (agent(other).affect.arousal / 100) + 10 * (agent(wife).affect.arousal / 100) + 8, 0, 100)","duration":{"min":3,"max":12},"tempo":"tempo.steady","gap":{"min":0,"max":0},"exclusivePair":true,"intensityBand":{"min":5,"max":5},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["finish","finish-him","finish-renderer","agenda:intimacy"],"checks":[],"effects":["add(agent(other).affect.arousal, 4)","add(agent(other).affect.tension, 2)","add(agent(wife).affect.arousal, 6)","add(agent(wife).affect.tension, 3)","set(agent(other).memory.lastFinishIntensity, 30)"],"mechanics":{"hands":"his hand finishing what the act started","body":"whatever part of her the act left bare, her hand, or the ground, close enough to spill on","sound":"his breath going short and the small sound at the end","response":"he comes where the move puts it, and she feels it land","pacing":"the last few strokes of the act, quickening","stopHint":"after he has finished, no further act"},"contract":{"mustInclude":["The finish, staged on the OPEN ACT the encounter actually reached: the handjob, the grinding, the oral, the penetration — whichever the act was. Show the release from that act (his hand, her mouth, the drag of her body, or the penetration if and only if the act is penetrative). Where the ending lands off her body — a Facial, the ground — he withdraws to it by the hand the mechanics name; that withdrawal is the finish's staging, not a new act, and it does not reset the encounter to before or after the open act. A finish on her hand is not a landing he pulls out to: her hand is already on him and the handjob is what brings him off - she is making him cum with her hand, and the cum ends up in her hand as a consequence, not a target. She may ask him to let go or not hold back and she may talk dirty, but she never asks him to finish on or in her hand and never asks where he wants it. Name the release and the substance: the first hot pulse, the next, the mess of it and where it ends up, and her body answering it; hold him through the last pulses and the quiet after. Do not stage a penetration the open act did not have, and do not begin another act."],"mustNot":["a fade to black or a cut away before the finish is on the page","a new act starting in this beat","a different outcome than the one the ending names, or a reaction that contradicts the register","a penetration the open act did not stage","'it' or 'the wet' in place of naming the cum and where it lands"],"stopCondition":"the finish is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":14,"betrayalWhat":"he finishes with her"}
```
