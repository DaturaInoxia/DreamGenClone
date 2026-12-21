---
kind: FactType
entryId: seen
scope: Global
title: A sighting
---

## Description
The engine's record that one agent SAW another in a place this beat: a is the observer, b the one seen, loc where. Written at commit for every ordered pair left in the same recorded scene location where the target is not concealed, on the Private channel (observer and target only). It is the only record of "I know where he is because I saw him"; believed presence is derived from it at read time and never stored.

## Source
- generated: AWARENESS-PROFILES-FIT.md (seen)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"observer","type":"Agent","required":true},{"name":"target","type":"Agent","required":true},{"name":"loc","type":"Location","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one sighting per visible ordered pair per beat, and only when the target is not concealed. Prose cannot claim a sighting."}
```
