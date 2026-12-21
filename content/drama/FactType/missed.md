---
kind: FactType
entryId: missed
scope: Global
title: The offer went unseen
---

## Description
A display was staged and the person it was aimed at did not look: `by` is the person who did not see it, `a` the one who offered it, `what` what was offered. It is the other half of `displayed` - `displayed` records the OFFER (she did it), and `missed` records that the offer landed on nobody. Without it the state believes the target saw every display he was in the room for, and the "a stranger watching" must-not cannot be enforced.

## Source
- generated: B-170 SESSION 4b579265 FIX BRIEF B4 (2026-11-28)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"by","type":"Agent","required":true},{"name":"a","type":"Agent","required":false},{"name":"what","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when the page shows a display going UNSEEN: the person it was aimed at did not look, was not in the room, or was looking somewhere else. Report it INSTEAD of a seen/watched fact for that person - 'Dean did not look up', 'he was facing the window', 'she turned and he had gone'. Never report both for the same person on the same display."}
```
