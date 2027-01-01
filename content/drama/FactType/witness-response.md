---
kind: FactType
entryId: witness-response
scope: Global
title: witness-response
---

## Description
Engine-owned record of the husband's resolved public-surface witness on a beat: what he perceived, what he knows, how he responded and why he missed. It is the plan's witness outcome, never extracted from prose, and it is written on Private so only the husband's own view reads it.

## Source
- decision: D-621 Slice 1 (2026-12-31, plan-time HusbandWitness)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"c","type":"Agent","required":true},{"name":"what","type":"Text","required":true},{"name":"perception","type":"Text","required":true},{"name":"knowledge","type":"Text","required":true},{"name":"response","type":"Text","required":true},{"name":"missReason","type":"Text","required":true},{"name":"sourceKind","type":"Text","required":true},{"name":"loc","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Engine-owned witness outcome; never extracted from prose."}
```
