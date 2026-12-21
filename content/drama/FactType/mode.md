---
kind: FactType
entryId: mode
scope: Global
title: A mode is on
---

## Description
A mode is on for this session: `name` names it (`wife-reawakening`). A mode is the end-game switch - it arms once, stays on for the session, and changes the game (the NSFW dial to 11). It is not a theme and not a modifier.

## Source
- generated: D-271 2026-12-09 - the situation model end-game mode, operator-ruled.

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"name","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it once the mode's conditions are met, and it persists for the session."}
```
