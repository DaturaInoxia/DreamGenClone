---
kind: Storylet
entryId: brief.slip-away.talk
scope: Global
title: Slip away to a quieter place and talk
---

## Description
A wife invites the other man to leave the noise and talk somewhere quieter. It is not a sexual declaration and does not open an encounter by itself.

## Source
- d628: talk-capable slip-away route

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (not unobservable(wife, other) or location(wife).privacy < 50) and count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other}))","interest":"35","tags":["content:route","agenda:conceal","content:social-route","witness:public-surface"],"checks":[],"effects":["fact('slipped-away', {a: wife, b: other, how: 'talk'}, channel: 'Public')","add(agent(wife).affect.thrill, 1)"],"contract":{"mustInclude":["She asks him to step away from the noise and talk where it is quieter, naming or pointing to {place}.","If her husband is present, she gives him a plausible cover for leaving - air, a drink, checking on something - and handles his attention before she goes.","The shared room remains behind them while they speak privately.","The resolved witness outcome decides whether he notices; never decide the husband's perception by the prose."],"mustNot":["a sexual declaration","physical contact","undressing","a climax or sexual act","unfounded husband discovery","the husband's perception decided by the prose instead of the resolved witness clause"],"stopCondition":"Stop once they have reached a quieter place and the conversation is beginning.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-if-needed"}
```
