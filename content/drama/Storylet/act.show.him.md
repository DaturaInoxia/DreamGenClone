---
kind: Storylet
entryId: act.show.him
scope: Global
title: act.show.him
---

## Description
His answer to her display: he takes his cock out for her and lets her look, strokes it while she watches, and she may touch
herself, put her hand to him, or take him in her mouth. One act, one beat, code `2c` — the empty rung between her bare skin
and her breasts — so "she showed him" has a beat in which he answers instead of the night falling back to another display.

## Source
- generated: DISPLAY-ANSWER (2026-11-29) (operator direction: "he needs to answer act.show.him as a rung, 'he takes it out for her; he strokes it, she looks, she may play with herself, may put her hand or mouth his cock'")
- corpus: content/drama/FactType/displayed.md#args (the `displayed` fact this act reads and writes)
- corpus: content/drama/Storylet/act.bare-skin.md#payload (the 2x rung this act sits after, code 2a -> 2c)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal \u003E= 10","strength":"agent(other).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027flash.pussy\u0027})) and agent(wife).affect.arousal \u003E= min(30 * (0.5 \u002B ((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2)), 92) and (count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other})) or not exists(fact(\u0027boundary-asserted\u0027, {a: wife, b: other, scene: world.scene.number})))","interest":"clamp(24 \u002B 34 * (agent(wife).affect.arousal / 100) \u002B 18 * (agent(wife).disposition.exhibitionism / 100) \u002B 14 * (agent(other).affect.arousal / 100) \u002B 10 * (agent(wife).sex.libido / 100) \u002B 12, 0, 100)","duration":{"min":5,"max":20},"tempo":"tempo.steady","gap":{"min":0,"max":0},"exclusivePair":true,"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["ladder","display-answer","content:om","agenda:pursue"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272c\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","fact(\u0027displayed\u0027, {a: other, b: wife, what: \u0027cock\u0027, deniability: \u0027unmistakable\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 10)","add(agent(wife).affect.thrill, 7)","add(agent(wife).affect.tension, 3)","add(agent(wife).disposition.boundaryFirmness, -0.5)","add(agent(other).affect.arousal, 6)","add(agent(other).affect.tension, 3)"],"mechanics":{"hands":"his hand wrapped round himself, slow and deliberate; hers flat on her own thigh, then not on her thigh","body":"his cock out and hard in his hand, her eyes on it, her own hand sliding down between her legs if she takes the invitation","sound":"the wet sound of his fist, her breathing changing, the small noise she makes when she touches herself","response":"she watches him stroke it, and her hand or her mouth goes to him when she has looked long enough","pacing":"his hand setting the pace, hers following it","stopHint":"the moment before she takes him in her hand or her mouth"},"contract":{"mustInclude":["He takes his cock out for her and lets her look: he strokes it while she watches, and she may touch herself, put her hand to him, or take him in her mouth.","She is a willing participant \u2014 this is not done to her, she is in it.","The beat ends on this act, not on the next one: one act per beat."],"mustNot":["a fade to black or a cut away before the act is on the page","a new act starting in this beat"],"stopCondition":"the act is on the page and finished","covertActions":[],"mustIncludeByRung":null},"betrayalGravity":18,"betrayalWhat":"his cock out for her"}
```
