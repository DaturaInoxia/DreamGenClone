---
kind: Storylet
entryId: wife.leading-question
scope: Global
title: Ask him a question that opens him
---

## Description
A pre-encounter question, not an act: she asks him one question that invites him to say what he wants - about what he likes, what his wife does not know, or what he has been thinking about all evening - and the page shows whether he answers it. Nothing is touched and the encounter does not open.

## Source
- generated: D-446 (2026-12-18, mirrored pre-advance parity for the advance/response model)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003e= 0","strength":"1 + agent(wife).need.attention"},"preconditions":"present(wife) and present(other) and together(wife, other)","interest":"clamp(7 + 5 * (agent(wife).sex.libido / 100) + 5 * (agent(wife).disposition.assertiveness / 100), 0, 24)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"clamp(0.35 + 1.15 * ((0.55 * (agent(other).sex.libido / 100) + 0.25 * (agent(other).affect.arousal / 100) + 0.20 * (dyad(other, wife).attraction / 100)) - (0.50 * (agent(other).disposition.conscience / 100) + 0.30 * (agent(other).disposition.boundaryFirmness / 100) + 0.20 * (agent(other).affect.guilt / 100))), 0.02, 0.98)","outcomes":[{"id":"lands","effects":["fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(other).affect.thrill, 6)","add(agent(wife).affect.confidence, 4)"],"contract":{"mustInclude":["She asks ONE question that invites him to say the thing himself - about what he likes, what his wife does not know, or what he has been thinking about all evening. He ANSWERS it, in his own words, and the answer is the thing that is spoken. Her question is not a proposition and names no act."],"mustNot":["an explicit proposition","the husband hearing the question or the answer","anyone touching anyone","a refusal or a postponement of the answer; his answer is an opening, not a no"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027agenda:opportunity\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 6)"],"contract":{"mustInclude":["She asks the question and he does NOT answer it: he turns it into a joke, or answers something else, or says nothing at all. The question is still on the page - the failure is his to answer, not hers to ask better."],"mustNot":["an explicit proposition","the husband hearing the question"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["She asks a question he can answer with the truth, and the page shows whether he does."],"mustNot":["[hard] a stranger watching","an explicit proposition or a named act","anyone touching anyone","a kiss or sexual contact"],"stopCondition":"the question is asked and answered, or left unanswered","covertActions":[],"mustIncludeByRung":null},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}]}
```
