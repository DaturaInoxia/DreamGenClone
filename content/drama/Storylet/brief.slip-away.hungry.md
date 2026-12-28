---
kind: Storylet
entryId: brief.slip-away.hungry
scope: Global
title: She slips away from the group, and she is going to him
---

## Description
She leaves the room the party is in without saying where she is going, and she is already thinking about the man she is walking toward. The hungry register: her appetite is the reason and her body is ahead of her excuses.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/slip-away.hungry)
- decision: D-591 (operator: *"the route beat must satisfy the advance gate itself"*. The route opens the encounter (D-590), so it writes the pair's advance gate - `wife-desire-other` plus `desire-spoken` - which is what the ladder acts admit.)

- decision: D-590d (operator: the route beat opens the encounter. The slip family was a per-NIGHT one-shot, so a night whose first encounter closed got no second one - the divergence night's baseline ran 37 beats with no encounter after head 11. The gate is now per ENCOUNTER: the route is available whenever the pair have no scene open.)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 22 * (agent(wife).need.sexual / 100) \u002B 12 * (agent(wife).need.attention / 100), 0, 40)","tags":["content:route","agenda:conceal","theme:brief-disappearance","content:relocation"],"checks":[],"effects":["fact(\u0027slipped-away\u0027, {a: wife, b: other, how: \u0027unnoticed\u0027}, channel: \u0027Public\u0027)","fact(\u0027wife-desire-other\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["She leaves the room the party is in without explaining it \u2014 and she is going to him: show her already deciding on the walk, her body ahead of her excuses. The register is hungry: what moves her is appetite, not escape; she is not leaving the party, she is going to a man.","She says what she wants out loud - the line is on the page, in her own words, and it is blunt. She does not explain where she has been or who she is leaving."],"mustNot":["physical contact between her and the other man","undressing","the husband noticing her go","any climax or sexual act"],"stopCondition":"Stop when she is away from the group and the room is behind her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-if-needed"}
```
