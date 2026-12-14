---
kind: FactType
entryId: cuckolded
scope: Global
title: She cuckolds him
---

## Description
The wife cuckolds her husband: she does it in front of him, tells him, or sends him to wait, and it is her choice and his cost. `a` is the wife, `b` the other man, `c` the husband, `how` what she did (in front of him / sent him to wait / told him). This is the non-consenting branch's fact: his humiliation is not the kink, it is the price.

## Source
- generated: D-281 2026-12-09 - the non-consenting cuckold, her exclusion act, operator-ruled.

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"c","type":"Agent","required":true},{"name":"how","type":"Text","required":true}],"effects":["add(agent(a).affect.thrill, 3)","add(agent(c).affect.tension, 4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The wife's exclusion act writes it on the Private channel: she and the other man perceive it, the husband perceives what he is made to see."}
```
