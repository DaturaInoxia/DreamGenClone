---
kind: FactType
entryId: drink-taken
scope: Global
title: drink-taken
---

## Description
A character has had another drink.

## Source
- generated: CONTENT-S2.md (section 3.2 drink-taken)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true}],"effects":["add(agent(a).affect.intoxication, 15)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character has had another drink.","genesisProposable":true}
```
