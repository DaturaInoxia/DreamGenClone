---
kind: FactType
entryId: intention
scope: Global
title: She said what she is about to do
---

## Description
A character stated, on the page, what they are going to do next: `a` is the one who declared it, `b` the person it is aimed at (when the declaration names one), `what` the action in their own words, and `horizon` how soon it is due (`this-beat` or `next-beat`). It is a PROMISE TO THE READER, not an outcome: nothing about it is decided, and a night in which it silently evaporates reads as a dropped thread. Selection prefers a beat that can discharge it; failing that, the next beat must show it abandoned. It is established by the words that make the promise, not by the action being carried out later.

## Source
- generated: B-170 SESSION 4b579265 FIX BRIEF B10 (2026-11-28)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":false},{"name":"what","type":"Text","required":true},{"name":"horizon","type":"Tag","required":false,"values":["this-beat","next-beat"]},{"name":"importance","type":"Tag","required":false,"values":["critical","major","minor"]}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted only when a character SAYS OUT LOUD what they are about to do next - 'I'll choose, but after I've pushed him', 'I'm going to find him before the night is over'. This INCLUDES a promise to another person about the next beat - 'I'll be right behind you', 'wait for me', 'I'll see you out' - even when the speaker names no plan beyond it. Not a wish, not a feeling: a stated plan or promise with a next action in it. Name the person it is aimed at in b when the plan or promise names one. A commitment is established by the words that make it, not by the action being carried out later; report it from the promise itself."}
```
