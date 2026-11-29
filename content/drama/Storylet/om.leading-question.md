---
kind: Storylet
entryId: om.leading-question
scope: Global
title: Ask the question that makes her say it first
---

## Description
The other man's **invitation to confess**: a question that invites her to say the thing herself, so the want is spoken in HER voice and not his. *"Does he know what you're like when you're bored?"* Owed by B5 (`OM-FAMILY-DESIGN` section 3): the family had no act that puts the words in her mouth, and a night where only the man states the desire never lets her own it.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28) (semantic-event seduction-push)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife)","interest":"7","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp(0.5 \u002B 1.15 * ((0.45 * (agent(wife).sex.libido / 100) \u002B 0.35 * (agent(wife).affect.arousal / 100) \u002B 0.20 * (dyad(wife, other).attraction / 100)) - (0.40 * (agent(wife).disposition.conscience / 100) \u002B 0.25 * (agent(wife).disposition.boundaryFirmness / 100) \u002B 0.20 * (1 - (location(wife).privacy / 100)) \u002B 0.15 * (agent(wife).affect.guilt / 100))), 0.02, 0.98)","outcomes":[{"id":"lands","effects":["fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 6)","add(agent(other).affect.confidence, 4)"],"contract":{"mustInclude":["He asks ONE question that invites her to say the thing herself - about what she likes, what her husband does not know, or what she has been thinking about all evening. She ANSWERS it, in her own words, and the answer is the thing that is spoken. His question is not a proposition and names no act."],"mustNot":["an explicit proposition","the husband hearing the question or the answer","anyone touching anyone"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027agenda:pursue\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 6)"],"contract":{"mustInclude":["He asks the question and she does NOT answer it: she turns it into a joke, or answers something else, or says nothing at all. The question is still on the page - the failure is hers to answer, not his to ask better."],"mustNot":["an explicit proposition","the husband hearing the question"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The other man asks a question she can answer with the truth, and the page shows whether she does."],"mustNot":["[hard] a stranger watching"],"stopCondition":"the question is asked and answered, or left unanswered","covertActions":[],"mustIncludeByRung":null}}
```
