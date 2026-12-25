---
kind: Storylet
entryId: om.proposition
scope: Global
title: Ask her, out loud, for tonight
---

## Description
The other man's **ask**: an unmistakable proposition - *"Do you want this, with me, tonight?"* - said in HIS register, because the same words read as a command from a dominant man, as a joke-with-a-door from a charmer, and as a fumbled half-sentence from an awkward one. It is the one om act that cannot be taken two ways, so it carries no deniability and its refusal is a real answer. The answer itself is resolved by the engine from the wife's own state and rendered on the page as accept, refuse, compromise or defer (`advance-answered`); the proposition carries no check and neither answer is extracted from prose.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28) (semantic-event seduction-push)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention >= 0","strength":"agent(other).sex.libido"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(4 + 5 * (agent(other).sex.libido / 100) + 5 * (agent(other).sex.sexualConfidence / 100) + 3 * (agent(other).disposition.assertiveness / 100) + 6 * (agent(other).affect.arousal / 100) + 5 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) + 2 * (dyad(other, wife).stakes / 100), 0, 22)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om","content:flirt","advance:formal"],"checks":[],"effects":["fact('asked', {a: other, b: wife}, channel: 'Private')","fact('advance-started', {a: other, b: wife, kind: 'formal', beat: 'om.proposition'}, channel: 'Private')"],"contract":{"mustInclude":["He asks her plainly for tonight, in ONE line that cannot be taken two ways, in his own register: declarative and waiting if he is a man who says things, oblique but unmistakable if he is not. The ask is on the page; the engine response clause states her answer."],"mustNot":["[hard] a stranger watching","a threat or a bargain","an act or sexual contact in this beat"],"stopCondition":"the ask is answered","covertActions":[],"mustIncludeByRung":null}}
```
