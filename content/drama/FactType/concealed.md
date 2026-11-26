---
kind: FactType
entryId: concealed
scope: Global
title: A character hidden alone
---

## Description
A single character hiding himself: behind the curtain, in the dark, in a crowd. `cover` is the short label (curtain / dark / crowd / none); `none` releases the concealment. He is not sighted while this is in force, so the room's knowledge of where he is never forms - while he still sees the room. It hides ONE agent; it does not hide a pair he is watching (that is `cover`).

## Source
- generated: AWARENESS-PROFILES-FIT.md (concealed)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"agent","type":"Agent","required":true},{"name":"cover","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. Content effects write it (channel Private) when a beat hides one character; the cover \u0027none\u0027 releases it. A concealed character is not sighted and cannot be named as present."}
```
