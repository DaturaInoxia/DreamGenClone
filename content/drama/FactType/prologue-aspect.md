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
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"code","type":"Tag","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"USE ONLY IN A PROLOGUE BEAT: report one fact for each declared prologue aspect the prose actually established, with args.code set to that aspect\u0027s code exactly as declared. Do not report an aspect the prose does not establish; an aspect that is missing is reported by its absence, never guessed."}
```
