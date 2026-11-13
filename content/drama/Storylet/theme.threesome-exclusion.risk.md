---
kind: Storylet
entryId: theme.threesome-exclusion.risk
scope: Global
title: Spontaneous Threesome Exclusion: The first subtle preference
---

## Description
The first subtle preference - A husband proposes a shared threesome; as his wife is caught up in the other man, his part fades until he is watching from outside a scene he cannot re-enter.

## Source
- legacy: RPThemes#threesome-spontaneous-exclusion-v4 (family threesome-exclusion; used from threesome-spontaneous-exclusion, threesome-spontaneous-exclusion-v2, threesome-spontaneous-exclusion-v3, threesome-spontaneous-exclusion-v4)
- legacy: RPThemePhaseGuidance#threesome-spontaneous-exclusion-v4 (Approaching concepts)
- legacy: RPThemeAIGuidanceNotes#threesome-spontaneous-exclusion-v4 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.novelty \u003E= 0","strength":"agent(husband).need.novelty"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(husband).need.novelty \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027threesome-exclusion\u0027, code: \u0027pattern\u0027}))","interest":"8","tags":["theme:threesome-exclusion","content:theme","agenda:encourage"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"husband","propensity":"agent(husband).need.novelty / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027threesome-exclusion\u0027, code: \u0027risk\u0027}, channel: \u0027Private\u0027)","fact(\u0027husband-arousal\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["The first subtle preference"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:threesome-exclusion:risk\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["the attempt is made and it goes nowhere"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Write the shared start: kissing, groping, clothes coming off with BOTH men actively involved.","Show subtle, natural preference for the other man \u2014 a longer kiss, her body turning toward him.","The husband is still fully engaged.","do not exclude him yet.","the shift must feel gradual, not malicious.","She is verbal about each time she is having an orgasm.","Wife\u0027s genuine enjoyment that naturally leads to exclusion.","The exclusion grows organically from wife\u0027s increasing enthusiasm."],"mustNot":["intentional humiliation","an angry husband","a malicious wife who knows what she is doing","male-on-male contact","the exclusion imposed from the start","Do not make this intentional cuckold degradation or humiliation.","Do not make husband angry\u2014he\u0027s shocked and confused, not enraged.","Do not skip the gradual progression from shared to excluded.","Do not make the wife malicious or aware of the emotional impact."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
