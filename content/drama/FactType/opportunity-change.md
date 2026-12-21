---
kind: FactType
entryId: opportunity-change
scope: Global
title: The window changed
---

## Description
The pair's window opened, narrowed or ended. `to` is the opportunity band now in force (`brief` / `some` / `long` / `open`), `why` the EVENT that moved it (`last-guest-left`, `phone-message`, `approach`, `lock-turned`, `husband-left`, `speech-announced`, `car-pulled-in`, `near-miss`), and `scene` where it happened. `a`/`b` name the pair when one pair's window moved; an environment event may name nobody.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 opportunity-change)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":false},{"name":"b","type":"Agent","required":false},{"name":"to","type":"Text","required":true},{"name":"why","type":"Text","required":true},{"name":"scene","type":"Number","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The frame.* beats write it (channel Private) together with the dyad.opportunity write. why is an event key (last-guest-left, phone-message, approach, lock-turned, husband-left, speech-announced, car-pulled-in, near-miss), never a time; to is an opportunity band."}
```
