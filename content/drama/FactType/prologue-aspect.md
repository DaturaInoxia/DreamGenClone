---
kind: FactType
entryId: prologue-aspect
scope: Global
title: Prologue aspect coverage
---

## Description
Bookkeeping fact the prologue extraction reports for each declared prologue aspect the prose established: it has no effects, decides no outcome, and is accepted without a prose deviation.

## Source
- generated: CONTENT-S2.md (FactType prologue-aspect)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"code","type":"Tag","required":true},{"name":"detail","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"USE ONLY IN A PROLOGUE BEAT: report one fact for each declared prologue aspect the prose actually established, with args.code set to that aspect\u0027s code exactly as declared, and args.detail set to the ONE concrete thing the page said about it, copied in the prose\u0027s own words (for relationship: what their sex life is like now, or what one of them wants - \u0027but you never ask\u0027). Do not report an aspect the prose does not establish, and never leave detail empty when the page stated the thing: a later beat and the breakfast closing pay it off."}
```
