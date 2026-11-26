---
kind: FactType
entryId: left-activity
scope: Global
title: He or she left an activity
---

## Description
A character leaves one of the evening's activities: a is the character, activity is what they left, in words. Written by the world movement beats on the Public channel beside the activity they took up.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (the movement beats' activity fact)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"activity","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The world movement beats write it when a character leaves an activity; the activity\u0027s name is the words the prose uses for it."}
```
