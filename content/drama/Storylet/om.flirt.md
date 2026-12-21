---
kind: Storylet
entryId: om.flirt
scope: Global
title: Say the line that can be taken two ways
---

## Description
The other man's **move**: one deniable remark aimed at her. A compliment she can laugh off, a double meaning, a guess about her. Not a goal, not a question about the evening - a line a reader could quote back. Owed by B5 (`OM-FAMILY-DESIGN` section 3): the family had strategy and reaction and almost no moves.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28) (semantic-event seduction-push)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention >= 0","strength":"agent(other).sex.libido"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife)","interest":"clamp(4 + 8 * (agent(other).sex.libido / 100) + 6 * (agent(other).sex.sexualConfidence / 100) + 5 * (agent(other).disposition.assertiveness / 100) + 6 * (agent(other).affect.arousal / 100) + 5 * (not exists(fact('intimacy-step', {a: wife, b: other})) ? 1 : 0) + 2 * (agent(other).drive.pursuit / 100) + 3 * (dyad(other, wife).access / 100), 0, 31)","duration":{"min":10,"max":25},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om","content:flirt"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"clamp((agent(other).sex.libido / 100 + (1 - agent(other).disposition.assertiveness / 100) + agent(other).affect.tension / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact('courted', {a: other, b: wife}, channel: 'Public')","add(agent(other).affect.confidence, 4)","add(agent(wife).affect.thrill, 4)"],"contract":{"mustInclude":["He says ONE line to her that a reader could quote back: a compliment with a second meaning, a guess about her, or a remark she can laugh off. The words are on the page, in his register. She hears the second meaning whether or not she takes it. It is deniable: it could have been only a compliment."],"mustNot":["a proposition or an explicit ask","the husband hearing it","anyone touching anyone"]},"endsEncounter":false},{"id":"falls-flat","effects":["fact('advance-refused', {a: other, b: wife, beat: 'agenda:pursue'}, channel: 'Private')","add(agent(other).affect.confidence, -4)"],"contract":{"mustInclude":["He says the line and it lands wrong: she answers it as if it were only what it said, and he has to let it go. The line is still on the page - the failure is hers not hearing it, or his reading of her being wrong, not the line being vague."],"mustNot":["a proposition or an explicit ask","the husband hearing it"]},"endsEncounter":false}]}],"effects":["fact('advance-started', {a: other, b: wife, kind: 'overture', beat: 'om.flirt'}, channel: 'Private')"],"contract":{"mustInclude":["The other man's move is ONE deniable remark that a reader could quote, and the page shows how she takes it."],"mustNot":["[hard] a stranger watching"],"stopCondition":"the line is said and answered, or not answered","covertActions":[],"mustIncludeByRung":null}}
```
