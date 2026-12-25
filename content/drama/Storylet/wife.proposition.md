---
kind: Storylet
entryId: wife.proposition
scope: Global
title: wife.proposition
---

## Description
A pre-encounter proposition, not an act: she asks him plainly for tonight, in her own register, and the page shows his answer — including a deferral. Nothing is touched and the encounter does not open. The answer is resolved by the engine from his own state and rendered on the page as accept, refuse, compromise or defer (`advance-answered`); the proposition carries no check and neither answer is extracted from prose.

## Source
- generated: D-443 (2026-12-18, wife-initiated pre-encounter beats)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003e= 0","strength":"1 + agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(4 + 5 * (agent(wife).sex.libido / 100) + 5 * (agent(wife).sex.sexualConfidence / 100) + 3 * (agent(wife).disposition.assertiveness / 100) + 6 * (agent(wife).affect.arousal / 100) + 5 * (not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) ? 1 : 0) + 2 * (agent(wife).drive.pursuit / 100), 0, 24)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","agenda:attention-seeking","content:flirt","advance:formal"],"checks":[],"effects":["fact(\u0027asked\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["She asks him plainly for tonight, in ONE line that cannot be taken two ways, in her own register. The ask is on the page; the engine response clause states his answer."],"mustNot":["[hard] a stranger watching","a threat or a bargain","an act or sexual contact in this beat"],"stopCondition":"the ask is answered","covertActions":[],"mustIncludeByRung":null}}
```
