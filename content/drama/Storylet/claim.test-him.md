---
kind: Storylet
entryId: claim.test-him
scope: Global
title: Put the advance to her husband and watch him
---

## Description
Her PROBE: she mentions the advance - or something close enough that he could hear it - and his reaction is the beat. Not a permission request: she is finding out what he would do, and his answer decides the night. The stance he takes is written as a `husband-stance` fact, which is what the mode policy and the discovery risk read.

## Source
- generated: B-170 D063-CLAIM-MODES-HANDOFF section 4.2 (2026-11-26)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and not exists(fact(\u0027accepted\u0027, {a: husband, b: wife}))","interest":"clamp(2 + 10 * (agent(wife).disposition.conscience / 100) + 8 * (agent(husband).disposition.attentiveness / 100), 0, 18)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:test-him","content:om"],"checks":[{"id":"beat","class":"Perception","subjectRole":"wife","propensity":"clamp(0.15 + 0.55 * (agent(husband).disposition.compersion / 100) + 0.20 * (agent(husband).disposition.attentiveness / 100) + 0.10 * (agent(husband).affect.arousal / 100), 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027husband-stance\u0027, {a: husband, b: wife, stance: \u0027watches\u0027, source: \u0027engine\u0027, knownToWife: \u0027true\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 10)"],"contract":{"mustInclude":["She puts it to him: one line that mentions the advance, or something close enough that he could hear it. His reaction is ONE concrete thing on the page - he asks a question, he goes quiet and stays, he looks at her too long, he reaches for his drink - not a general mood. He does not touch the other man and no threesome starts here."],"mustNot":["a permission request or a demand that he answer","anyone touching anyone"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027husband-stance\u0027, {a: husband, b: wife, stance: \u0027refuses\u0027, source: \u0027engine\u0027, knownToWife: \u0027true\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 15)"],"contract":{"mustInclude":["She puts it to him and he does NOT take it well, or does not hear it at all: the page shows his one concrete reaction - he says no, he changes the subject, he misses it entirely - and what it costs her to have said it."],"mustNot":["a permission request or a demand that he answer","anyone touching anyone"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["She tests him with one line, and his reaction is on the page as one concrete thing."],"mustNot":["a permission request","anyone touching anyone"],"stopCondition":"the line is said and he reacts, or does not","covertActions":[],"mustIncludeByRung":null}}
```
