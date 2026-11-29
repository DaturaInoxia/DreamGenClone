---
kind: Storylet
entryId: om.proposition
scope: Global
title: Ask her, out loud, for tonight
---

## Description
The other man's **ask**: an unmistakable proposition - *"Do you want this, with me, tonight?"* - said in HIS register, because the same words read as a command from a dominant man, as a joke-with-a-door from a charmer, and as a fumbled half-sentence from an awkward one. It is the one om act that cannot be taken two ways, so it carries no deniability and its refusal is a real answer.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28) (semantic-event seduction-push)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife)","interest":"8","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp(0.5 \u002B 1.15 * ((0.45 * (agent(wife).sex.libido / 100) \u002B 0.35 * (agent(wife).affect.arousal / 100) \u002B 0.20 * (dyad(wife, other).attraction / 100)) - (0.40 * (agent(wife).disposition.conscience / 100) \u002B 0.25 * (agent(wife).disposition.boundaryFirmness / 100) \u002B 0.20 * (1 - (location(wife).privacy / 100)) \u002B 0.15 * (agent(wife).affect.guilt / 100))), 0.02, 0.98)","outcomes":[{"id":"lands","effects":["fact(\u0027asked\u0027, {a: other, b: wife}, channel: \u0027Private\u0027)","fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 6)","add(agent(other).affect.tension, 4)"],"contract":{"mustInclude":["He asks her plainly for tonight, in ONE line that cannot be taken two ways, in his own register: declarative and waiting if he is a man who says things, oblique but unmistakable if he is a charmer, half-said and corrected if he is not. She answers it - not in this beat if the answer is a deferral, but the ask is on the page."],"mustNot":["anyone touching anyone","the husband hearing it","a threat or a bargain"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027agenda:pursue\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.confidence, -6)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["He asks and she says no, or does not answer at all: the page shows what the no costs one of them - his face, or her hands, or the sentence she says instead. The ask is on the page and the answer is a real one."],"mustNot":["anyone touching anyone","a threat or a bargain"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The other man asks for tonight in his own register, and the page shows the answer - including a deferral, which is an answer."],"mustNot":["[hard] a stranger watching","a threat or a bargain"],"stopCondition":"the ask is answered, or she leaves it unanswered","covertActions":[],"mustIncludeByRung":null}}
```
