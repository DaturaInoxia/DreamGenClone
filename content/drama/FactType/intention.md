---
kind: FactType
entryId: intention
scope: Global
title: She said what she is about to do
---

## Description
A character stated, on the page, what they are going to do next: `a` is the one who declared it, `b` the person it is aimed at (when the declaration names one), `what` the action in their own words, and `horizon` how soon it is due (`this-beat` or `next-beat`). It is a PROMISE TO THE READER, not an outcome: nothing about it is decided, and a night in which it silently evaporates reads as a dropped thread. Selection prefers a beat that can discharge it; failing that, the next beat must show it abandoned.

## Source
- generated: B-170 SESSION 4b579265 FIX BRIEF B10 (2026-11-28)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":false},{"name":"what","type":"Text","required":true},{"name":"horizon","type":"Tag","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted only when a character SAYS OUT LOUD what they are about to do next - 'I'll choose, but after I've pushed him', 'I'm going to find him before the night is over'. Not a wish, not a feeling: a stated plan with a next action in it. Name the person it is aimed at in b when the plan names one."}
```
