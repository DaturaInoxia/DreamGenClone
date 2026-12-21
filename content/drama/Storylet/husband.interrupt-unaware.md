---
kind: Storylet
entryId: husband.interrupt-unaware
scope: Global
title: Come in without seeing it
---

## Description
He comes in with a drink, a bowl, a question about the ice or the fire or the car - and registers nothing that is wrong.

## Source
- generated: B-170 D-117 (2026-11-28)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.perceptiveness \u003C= 30","strength":"clamp((100 - agent(husband).disposition.perceptiveness) / 10, 0, 10)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and agent(husband).disposition.perceptiveness \u003C= 30 and (exists(fact(\u0027intimacy-step\u0027, {a: wife})) or together(husband, wife)) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027suspects\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027knows-and-ignores\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027confronts\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027permits\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027watches\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027refuses\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027joins\u0027})) and not exists(fact(\u0027husband-stance\u0027, {a: husband, stance: \u0027passive-allow\u0027}))","interest":"clamp(3 \u002B 4 * ((100 - agent(husband).disposition.perceptiveness) / 100) \u002B 1 * (agent(husband).affect.confidence / 100), 0, 8)","tags":["agenda:oblivious"],"checks":[],"effects":["fact(\u0027husband-stance\u0027, {a: husband, b: wife, stance: \u0027unaware\u0027, source: \u0027prose\u0027, knownToWife: \u0027false\u0027}, channel: \u0027Private\u0027)","fact(\u0027interrupted\u0027, {a: husband, b: wife, how: \u0027unaware\u0027}, channel: \u0027Public\u0027)","move_to(\u0027husband\u0027, \u0027wife\u0027)"],"contract":{"mustInclude":["He comes in carrying something - a drink, a bowl, a question about the fire or the ice or the car - and does not register one thing that is wrong: her flush, her breath, the button undone, the blouse sitting wrong, the other man standing too close.","He talks about his own small business - the ice, the fire, the car, the drive home - and puts a hand on her shoulder without looking at her face, and is pleased with himself for having found her.","If the other man is there he greets him warmly, with no suspicion at all.","His private thoughts are about the party, the ice and being pleased to have found her - never about her state."],"mustNot":["any suspicion","any accusation","any question about what they were doing","any noticing of the flush, the button, the rumple or the blouse","any \"are you all right?\"","any private thought that she seems different tonight"],"stopCondition":"Stop when he has settled into the room, pleased, having seen nothing.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":8,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
