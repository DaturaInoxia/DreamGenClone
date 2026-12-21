---
kind: FactType
entryId: activity-passed
scope: Global
title: An activity happened, at low resolution
---

## Description
One of the evening's activities HAPPENED, but it passed in a sentence rather than in played beats: activity is the activity's id, place the room it happened in, minutes how long it ran. Written by the engine's chooser when it passes an activity (STEP 11), so a later beat can say the meal happened without the meal ever having been staged. It says the evening moved through the activity, not what anybody did in it.

## Source
- generated: STEP 11 - THE CHOOSER (the pass's low-resolution activity fact)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"activity","type":"Text","required":true},{"name":"place","type":"Text","required":true},{"name":"minutes","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it when the chooser passes an activity: the evening went through it in one sentence, and this is the low-resolution record later beats may refer to."}
```
