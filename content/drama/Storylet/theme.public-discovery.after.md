---
kind: Storylet
entryId: theme.public-discovery.after
scope: Global
title: Infidelity with Public Discovery: What cannot be unknown
---

## Description
What cannot be unknown - The husband discovers the transgression or already knows, and the public setting constrains what he can do about it; the emotional fallout, not the sex, is the centre.

## Source
- legacy: RPThemes#infidelity-public-discovery (family public-discovery; used from infidelity-public-discovery)
- legacy: RPThemePhaseGuidance#infidelity-public-discovery (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-discovery (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.jealousy \u003E= 0","strength":"agent(husband).affect.jealousy"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"present(husband) and present(wife) and (agent(husband).affect.jealousy \u003E= 5 or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-discovery\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:public-discovery","content:theme","agenda:watchful"],"checks":[{"id":"beat","class":"Perception","subjectRole":"husband","propensity":"agent(husband).affect.jealousy / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-discovery\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","fact(\u0027hides-knows\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.jealousy, -2)","add(agent(wife).affect.guilt, 3)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["What cannot be unknown"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027theme:public-discovery:after\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 3)","add(agent(husband).affect.confidence, -1)"],"contract":{"mustInclude":["the noticing does not happen and the concealment holds"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The relationship is permanently altered by what he knows.","Trust must be rebuilt or the relationship ends.","The knowledge cannot be unknown, and the future carries it.","The focus is on betrayal and emotional fallout, not voyeuristic arousal.","Visual and auditory details of discovery are important (what they saw/heard)."],"mustNot":["voyeuristic arousal","a quick resolution of the betrayal","a wife who is instantly and completely remorseful","a consensual arrangement","an emotional processing that the prose skips","Do not include voyeuristic arousal (that\u0027s a different theme: secret-voyeur-discovery).","Do not resolve the betrayal quickly - this is emotionally significant.","Do not skip the emotional processing - the discovering partner\u0027s turmoil is core.","Do not make the transgressor immediately remorseful - they may be defensive or in denial.","Do not conflate with hotwife scenarios - this is not consensual."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
