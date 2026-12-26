---
kind: Storylet
entryId: cover.pair.take
scope: Global
title: Get out of sight together
---

## Description
A pair who can be seen get under one cover Ã¢â‚¬â€ a table, a counter, the dark at the edge of the room Ã¢â‚¬â€ and the room goes on without noticing. The first content writer of `cover(a, b, kind)` (FINISH-SYSTEM-DESIGN A.1; AWARENESS-PROFILES-FIT section 2).

## Source
- generated: FINISH-SYSTEM-DESIGN.md (A.1 concealment path (S1b) cover.pair.take)
- decision: D-583 (interest cap raised 60 to 75; at cap 60 the beat held only ~1-3% of the weighted draw and was never drawn in session 1bdca4e3 despite being eligible at beats 25-30 and 40)
- decision: D-584 (the cap was never the binding constraint - cover's interest ran under 60 - so the formula is rewritten to read the new `affect.venturesome` dimension and scale up to cap 120; the uninhibited wife ranges venturesome 75-95 so a fully-willing character is genuinely choosable for this beat)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 10","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027courted\u0027, {a: other, b: wife})) or exists(fact(\u0027wife-desire-other\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))) and (not unobservable(wife, other) or location(wife).privacy \u003C= 45)","interest":"clamp(29 \u002B 144 * (agent(wife).affect.arousal / 100) \u002B 168 * (1 - location(wife).privacy / 100) \u002B 216 * (agent(wife).affect.venturesome / 100) \u002B 96 * clamp(agent(wife).affect.thrill / 100, 0, 1) \u002B 72 * (agent(wife).sex.libido / 100), 0, 720)","tags":["content:route","agenda:conceal","content:concealment"],"checks":[],"effects":["fact(\u0027cover\u0027, {a: wife, b: other, kind: \u0027table\u0027}, channel: \u0027Private\u0027)","fact(\u0027cover-change\u0027, {a: wife, b: other, to: \u0027table\u0027, how: \u0027taken\u0027, scene: world.scene.number}, channel: \u0027Public\u0027)","set(dyad(wife, other).concealment, 50)","add(agent(wife).affect.thrill, 6)","add(agent(other).affect.thrill, 4)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["They have to be out of sight, and they get there together: a hand pulls the other down, a coat comes over a lap, a table, a counter, the back of a sofa or the dark at the edge of the room \u2014 name the thing they put between themselves and the room and show the moment the room stops being able to see them. Whoever else is there stays on the page, unaware.","The risk is the charge: show that being nearly seen is what makes this better, and keep both of them quiet and careful."],"mustNot":["a discovery of the affair","a confession of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","another character touching either of them"],"stopCondition":"Stop once they are hidden and the room has gone on without noticing.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
