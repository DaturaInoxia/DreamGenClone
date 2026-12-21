---
kind: Storylet
entryId: wife.flirt
scope: Global
title: wife.flirt
---

## Description
A pre-encounter flirt, not an act: she says one line a reader could quote back — a compliment with a second meaning, a guess about him, or a remark he can laugh off — in her own register. He hears the second meaning whether or not he takes it. Nothing is touched and the encounter does not open.

## Source
- generated: D-443 (2026-12-18, wife-initiated pre-encounter beats)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention >= 0","strength":"1 + agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other)","interest":"clamp(4 + 8 * (agent(wife).sex.libido / 100) + 6 * (agent(wife).sex.sexualConfidence / 100) + 5 * (agent(wife).disposition.assertiveness / 100) + 6 * (agent(wife).affect.arousal / 100) + 5 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) + 2 * (agent(wife).drive.pursuit / 100) + 3 * (dyad(wife, other).access / 100), 0, 31)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp((agent(wife).sex.libido / 100 + (1 - agent(wife).disposition.assertiveness / 100) + agent(wife).affect.tension / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact('wife-desire-other', {a: wife, b: other}, channel: 'Private')","add(agent(wife).affect.thrill, 4)","add(agent(other).affect.arousal, 2)"],"contract":{"mustInclude":["She says ONE line to him that a reader could quote back: a compliment with a second meaning, a guess about him, or a remark he can laugh off. The words are on the page, in her register. He hears the second meaning whether or not he takes it. It is deniable: it could have been only a compliment."],"mustNot":["a proposition or an explicit ask","a kiss or sexual contact","the husband hearing it"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact('advance-refused', {a: wife, b: other, beat: 'content:flirt'}, channel: 'Private')","add(agent(wife).affect.confidence, -4)"],"contract":{"mustInclude":["She says the line and it lands wrong: he answers it as if it were only what it said, and she has to let it go. The line is still on the page - the failure is his not hearing it, or her reading of him being wrong, not the line being vague."],"mustNot":["a proposition or an explicit ask","a kiss or sexual contact","the husband hearing it"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["She makes one deniable move on him: a compliment with a second meaning, a guess about him, or a remark he can laugh off. The words are on the page, in her register, and how he takes them is shown."],"mustNot":["[hard] a stranger watching"],"stopCondition":"the line is said and answered, or not answered","covertActions":[],"mustIncludeByRung":null}}
```
