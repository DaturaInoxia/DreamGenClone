---
kind: FactType
entryId: following
scope: Global
title: One character following another
---

## Description
A PAIR ACTION: `b` is following `a` - his steps behind her on the boards, him a few paces back, him coming after her when she walks away. It is weaker than `led` (nobody is directing) and stronger than a shared location (they are moving together, one behind the other). While it stands, a beat may not open with either of them somewhere else and the other left behind.

## Source
- generated: B-170 D-076 guard, part 1 (2026-11-26)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when one of the pair is behind the other and moving with them - 'his steps behind her', 'he came after her', 'she heard him on the boards', 'he followed her out'. The follower is `b`. NOT a shared location: both being in the garden is not this fact. NOT when she sends him away or he stops. This fact records the pairing, not the place: each walker still needs their own moved (or arrived) fact with loc, or the map leaves them behind."}
```
