---
kind: Storylet
entryId: brief.hide-mark.brazen
scope: Global
title: The detail she hides on return, and enjoys hiding
---

## Description
Something of what she did is still on her, and she hides it from the husband who is looking at her — with a smile. The brazen register: her confidence and her self-regard are the reason the correction is a game she is winning.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/hide-mark.brazen)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence \u003E= 0","strength":"1 \u002B agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and together(wife, husband) and exists(fact(\u0027returned-composed\u0027, {a: wife})) and not exists(fact(\u0027mark-hidden\u0027, {a: wife}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.confidence / 100) \u002B 14 * (agent(wife).disposition.selfRegard / 100), 0, 36)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027mark-hidden\u0027, {a: wife, b: husband, what: \u0027a flush she blames on the wine\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 2)","add(agent(wife).affect.confidence, 1)"],"contract":{"mustInclude":["Something of what she did is still on her and her husband is looking at her. She turns the collar, fixes her hair, blames the wine \u2014 and she does it with a smile, meeting his eyes while she does it. The register is brazen: her confidence is the reason the correction is not a flinch, and the near-exposure is the best part of her evening. He sees only her face."],"mustNot":["physical contact with anyone","the husband seeing the mark","undressing","any sexual act"],"stopCondition":"Stop when the detail is hidden and he has looked away.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
