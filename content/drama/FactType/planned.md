---
kind: FactType
entryId: planned
scope: Global
title: A future was promised
---

## Description
Someone proposed or accepted a FUTURE meeting, with a concrete `when` (after the party, next week, when her husband is away) and optionally `what`. "Sometime" is not a when.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":false},{"name":"when","type":"Text","required":true},{"name":"what","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when someone proposes or accepts a FUTURE meeting, with a concrete when (after the party, next week, when her husband is away, at the hotel on Thursday). 'Sometime' and 'soon' are not a when, and a wish is not a plan."}
```
