---
kind: FactType
entryId: husband-stance
scope: Global
title: Where the husband stands
---

## Description
Axis B of D-063: what the husband knows and has done about it. `a` is the husband, `b` the wife, `stance` is one of `unaware`, `suspects`, `passive-allow`, `prefers-not-to-know`, `watches`, `joins`, `refuses`, `source` is `prose` or `engine`, and `knownToWife` is `true` or `false` - he may have decided without her knowing. It is written ONLY when the axis actually moves: a test-him probe, a watching beat, a conversation in which he says something about the advance, or his private turning into action. A neutral line - a greeting, "I was looking for my wife", a question about the room - is not a stance; `confronts` requires him to say or do something about the advance.

## Source
- generated: B-170 D063-CLAIM-MODES-HANDOFF (2026-11-26)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"stance","type":"Tag","required":true},{"name":"source","type":"Tag","required":false},{"name":"knownToWife","type":"Tag","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted ONLY when the husband's position actually changes on the page: he says or does something about the advance (a confrontation, a permission, a refusal, a joining), he watches (openly or by not looking away), he leaves, or he joins. stance is exactly one of unaware, suspects, knows-and-ignores, confronts, permits, passive-allow, prefers-not-to-know, watches, joins, refuses. A neutral line - a greeting, \"I was looking for my wife\", a question about the room - a general mood, a suspicion nobody acts on, or a husband who is simply present is NOT this fact; confronts requires a stance act about the advance. knownToWife is true when she has seen or heard his position and false when he decided without telling her."}
```
