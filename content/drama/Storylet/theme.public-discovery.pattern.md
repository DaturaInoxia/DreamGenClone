---
kind: Storylet
entryId: theme.public-discovery.pattern
scope: Global
title: Infidelity with Public Discovery: He finds the evidence
---

## Description
He finds the evidence - The husband discovers the transgression or already knows, and the public setting constrains what he can do about it; the emotional fallout, not the sex, is the centre.

## Source
- legacy: RPThemes#infidelity-public-discovery (family public-discovery; used from infidelity-public-discovery)
- legacy: RPThemePhaseGuidance#infidelity-public-discovery (Committed concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-discovery (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.jealousy \u003E= 0","strength":"agent(husband).affect.jealousy"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"present(husband) and together(wife, other) and (agent(husband).affect.jealousy \u003E= 5 or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-discovery\u0027, code: \u0027spark\u0027}))","interest":"7","tags":["theme:public-discovery","content:theme","agenda:watchful"],"checks":[{"id":"beat","class":"Perception","subjectRole":"husband","propensity":"agent(husband).affect.jealousy / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-discovery\u0027, code: \u0027pattern\u0027}, channel: \u0027Private\u0027)","fact(\u0027evidence-found\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.jealousy, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He finds the evidence"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:public-discovery:pattern\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["He sees, hears, or finds something that confirms what he feared.","His body reacts before his mind does: shaking, nausea, rage, or numbness.","He decides whether to confront now, wait, or pretend nothing happened.","The emotional impact of betrayal is central: anger, hurt, shock, confusion.","The discovering partner\u0027s physical reactions to betrayal should be described."],"mustNot":["voyeuristic arousal","a quick resolution of the betrayal","a wife who is instantly and completely remorseful","a consensual arrangement","an emotional processing that the prose skips","Do not include voyeuristic arousal (that\u0027s a different theme: secret-voyeur-discovery).","Do not resolve the betrayal quickly - this is emotionally significant.","Do not skip the emotional processing - the discovering partner\u0027s turmoil is core.","Do not make the transgressor immediately remorseful - they may be defensive or in denial.","Do not conflate with hotwife scenarios - this is not consensual."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
