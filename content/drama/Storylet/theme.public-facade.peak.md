---
kind: Storylet
entryId: theme.public-facade.peak
scope: Global
title: Infidelity with Public Facade: Composure through the release
---

## Description
Composure through the release - The wife carries on an intimate transgression in the shared social space while her husband is present and unaware, and performs normalcy through every near miss.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; used from infidelity-public-facade-v3, infidelity-public-facade-v4)
- legacy: RPThemePhaseGuidance#infidelity-public-facade-v4 (Climax concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-public-facade-v4 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal \u003E= 0","strength":"agent(wife).affect.arousal"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(husband, wife) and together(wife, other) and (agent(wife).affect.arousal \u003E= 20) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade\u0027, code: \u0027risk\u0027}))","interest":"8","tags":["theme:public-facade","content:theme","agenda:conceal"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027public-facade\u0027, code: \u0027peak\u0027}, channel: \u0027Private\u0027)","fact(\u0027forbidden-touch\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["Composure through the release"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:public-facade:peak\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 3)","add(agent(wife).affect.confidence, -1)"],"contract":{"mustInclude":["the attempt is made and it goes nowhere"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Composure maintenance is the dramatic tension - sustain a plausible social surface (conversation, eye contact, visible normalcy) during the act.","Stay within the shared space / within plausible concealment.","a brief adjacent quick-release is allowed only when concealment is not plausible, followed by immediate return.","After release: clothing adjusted, composure restored, return to the social flow without a visible break.","Characters in the same room can see, hear, and notice each other.","The transgressor\u0027s ability to maintain composure is central to the scenario.","The other party should be aware of the risk and may find it thrilling."],"mustNot":["a private room or a closed door","the husband noticing the act","an explicit act in plain sight of strangers","a visible break in the wife\u0027s composure","a scene that removes the social setting","Do not remove the social setting - proximity to others remains relevant.","Do not eliminate the facade - the ability to act normal (and speak normally) is core to the scenario.","Do not make the transgression obvious through body language, facial expressions, or voice (except internally narrated).","A man cannot penetrate a women in plain site of other people without being seen.","Do not close or lock doors."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
