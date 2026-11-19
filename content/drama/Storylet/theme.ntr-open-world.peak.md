---
kind: Storylet
entryId: theme.ntr-open-world.peak
scope: Global
title: NTR Open World: The point of decision
---

## Description
The point of decision - An open triangle of wife, husband and other man in which no outcome is prescribed; each character's live state and intent decide whether anything happens at all.

## Source
- legacy: RPThemes#ntr-open-world (family ntr-open-world; used from ntr-open-world)
- legacy: RPThemePhaseGuidance#ntr-open-world (Climax concepts)
- legacy: RPThemeAIGuidanceNotes#ntr-open-world (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).drive.pursuit \u003E= 0","strength":"agent(other).drive.pursuit"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).disposition.receptivity \u003E= 40) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027ntr-open-world\u0027, code: \u0027risk\u0027}))","interest":"8","tags":["theme:ntr-open-world","content:theme","agenda:pursue"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"agent(other).drive.pursuit / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027ntr-open-world\u0027, code: \u0027peak\u0027}, channel: \u0027Private\u0027)","fact(\u0027betrayal-committed\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(other).drive.pursuit, 2)"],"contract":{"mustInclude":["The point of decision"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027theme:ntr-open-world:peak\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 3)","add(agent(other).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - the admission does not come out, she swallows it, and the scene moves on with it still unsaid. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The point of decision is here: consummation, refusal, or a deliberate step back are all valid.","If she crosses, write it in full sensory detail; if she does not, write the refusal with equal weight.","The husband\u0027s response is state-driven, never a scripted reveal.","The theme is a frame.","The Other Man\u0027s role is to seduce and advance.","A desire surge or a restraint collapse changes what the Wife will do next."],"mustNot":["a forced outcome","a predetermined direction","a wife who must cheat","a husband who must remain oblivious","a narrator who explains what the encounter meant","Do not force progression.","Do not carpet-bomb the husband with obliviousness or the wife with instant betrayal.","Do not prescribe which direction any character must take in guidance or directive text."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
