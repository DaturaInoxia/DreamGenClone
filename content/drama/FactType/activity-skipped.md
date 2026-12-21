---
kind: FactType
entryId: activity-skipped
scope: Global
title: An activity did not happen
---

## Description
One of the evening's activities did NOT happen: activity is the activity's id, place the room it would have happened in, reason the chooser's own words for why (the games never started). Written by the engine's chooser on the FIRST skip of an activity only, so re-reading a closed activity beat by beat does not flood the store. It records a miss, not a scene that was played and ended.

## Source
- generated: STEP 11 - THE CHOOSER (the skip's miss fact)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"activity","type":"Text","required":true},{"name":"place","type":"Text","required":true},{"name":"reason","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it when the chooser decides an activity does not happen at all; the reason is the chooser\u0027s own sentence, not prose."}
```
