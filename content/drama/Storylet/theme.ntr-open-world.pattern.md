---
kind: Storylet
entryId: theme.ntr-open-world.pattern
scope: Global
title: NTR Open World: The triangle in motion
---

## Description
The triangle in motion - An open triangle of wife, husband and other man in which no outcome is prescribed; each character's live state and intent decide whether anything happens at all.

## Source
- legacy: RPThemes#ntr-open-world (family ntr-open-world; used from ntr-open-world)
- legacy: RPThemePhaseGuidance#ntr-open-world (Committed concepts)
- legacy: RPThemeAIGuidanceNotes#ntr-open-world (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).drive.pursuit \u003E= 0","strength":"agent(other).drive.pursuit"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).disposition.receptivity \u003E= 40) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027ntr-open-world\u0027, code: \u0027spark\u0027}))","interest":"7","tags":["theme:ntr-open-world","content:theme","agenda:pursue"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"agent(other).drive.pursuit / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027ntr-open-world\u0027, code: \u0027pattern\u0027}, channel: \u0027Private\u0027)","fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(other).drive.pursuit, 2)"],"contract":{"mustInclude":["The triangle in motion"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027theme:ntr-open-world:pattern\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 3)","add(agent(other).affect.confidence, -1)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The triangle is in motion because the characters\u0027 states have brought them together.","The other man\u0027s pursuit may land, stall, or meet resistance.","The husband may notice, suspect, enable, or remain blind; his state decides.","All narrative direction is delegated to the characters\u0027 live state (stat text, behavioral frames) and role intents.","The Wife is the hinge.","The interaction of the three intents \u2014 Wife as hinge, OtherMan advancing, Husband blocking/yielding \u2014 is what produces the story."],"mustNot":["a forced outcome","a predetermined direction","a wife who must cheat","a husband who must remain oblivious","a narrator who explains what the encounter meant","Do not force progression.","Do not carpet-bomb the husband with obliviousness or the wife with instant betrayal.","Do not prescribe which direction any character must take in guidance or directive text."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
