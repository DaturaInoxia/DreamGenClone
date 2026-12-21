---
kind: Vocabulary
entryId: frame-opportunity-bands
scope: Global
title: Frame opportunity bands
---

## Description
The one FOUR-band partition (the engine's other readings reuse the <=33 / 34-66 / >=67 partition; this one is authored once here and asserted against the constants). It reads the window, not the clock: brief 0-24, some 25-49, long 50-79, open 80-100. A place's band and the environment's band are intersected by taking the NARROWER, so the corridor stays brief at any pacing (SCENE-FRAMING DESIGN A.3, D.4).

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 frame-opportunity-bands)

## Payload
```json
{"listId":"frame-opportunity-bands","entries":[{"key":"brief","label":"0-24, brief","description":"Minutes, not an hour: a corridor, a doorway, the moment before someone comes. | Beats: at most 2"},{"key":"some","label":"25-49, some","description":"A little while and no more: a lunch break, a room at a party, a bathhouse. | Beats: at most 8"},{"key":"long","label":"50-79, long","description":"The evening if nothing calls them away: a guest room they are staying in. | Beats: the pacing\u0027s own"},{"key":"open","label":"80-100, open","description":"Nothing in the world is hurrying them: an empty house, the park asleep. | Beats: the pacing\u0027s own"}]}
```
