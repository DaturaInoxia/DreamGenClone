---
kind: Storylet
entryId: theme.brief-disappearance.after
scope: Global
title: Infidelity with Brief Disappearance: Back in the room, the secret intact
---

## Description
Back in the room, the secret intact - The wife slips away from a social event for short, escalating encounters and returns composed, managing excuses and the contrast between the hidden room and the husband she rejoins.

## Source
- legacy: RPThemes#infidelity-brief-disappearance-v3 (family brief-disappearance; used from infidelity-brief-disappearance, infidelity-brief-disappearance-v2, infidelity-brief-disappearance-v3)
- legacy: RPThemePhaseGuidance#infidelity-brief-disappearance-v3 (Reset concepts)
- legacy: RPThemeAIGuidanceNotes#infidelity-brief-disappearance-v3 (hard constraints, key elements, interaction dynamics and avoidances)
- generated: theme-conversion (CONTENT-MIGRATION-PLAN 4.1 no-script rules)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and (agent(wife).need.attention \u003E= 30) and exists(fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027brief-disappearance\u0027, code: \u0027peak\u0027}))","interest":"5","tags":["theme:brief-disappearance","content:theme","agenda:opportunity"],"checks":[{"id":"beat","class":"Presence","subjectRole":"wife","propensity":"agent(wife).disposition.receptivity / 100","outcomes":[{"id":"lands","effects":["fact(\u0027theme-step\u0027, {a: wife, b: other, theme: \u0027brief-disappearance\u0027, code: \u0027after\u0027}, channel: \u0027Private\u0027)","move_to(\u0027wife\u0027, \u0027husband\u0027)","add(agent(wife).affect.thrill, -2)","add(agent(wife).affect.guilt, 3)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["Back in the room, the secret intact"],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027theme:brief-disappearance:after\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 3)","add(agent(wife).affect.confidence, -1)"],"contract":{"mustInclude":["the character is not present and the move does not happen"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Close the event with the secret intact and the pattern established for future events.","Write the husband\u0027s accepting response to the absences and the wife\u0027s private reflection on the night.","The contrast between the public social space and private hidden encounters.","The other party should coordinate timing and signals for departures."],"mustNot":["a disappearance the husband plainly sees through","a discovery during the event","an implausibly long absence","an encounter in a place with no plausible cover","a return that skips the husband entirely","Do not remove the social setting\u2014the proximity to the event is critical.","Do not make disappearances too long or obvious\u2014they must remain plausible.","Do not skip the excuse-making process\u2014how transgressor explains absences is key.","Do not make the transgression obvious through appearance upon return (or describe efforts to conceal).","Do not frame the other man as an unknown newcomer, tourist, or one-night outsider."],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
