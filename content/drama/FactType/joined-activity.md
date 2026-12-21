---
kind: FactType
entryId: joined-activity
scope: Global
title: He or she took up an activity
---

## Description
A character takes up one of the evening's activities: a is the character, activity is the activity's name in words. Written by the world movement beats on the Public channel when someone chooses a table, the garden, the tub or their bed.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (the movement beats' activity fact)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"activity","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The world movement beats write it when a character takes up an activity; the activity\u0027s name is the words the prose uses for it."}
```
