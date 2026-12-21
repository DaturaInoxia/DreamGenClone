---
kind: FactType
entryId: sexual-contact
scope: Global
title: The first genital contact of a pair
---

## Description
The granular record of WHAT the wife and one other man did, written by the engine at their first genital contact — `manual` (a hand on him or on her), `oral` (a mouth on him or on her) or `penetrative` (intercourse). One fact per pair, at the moment of the contact, whether or not the encounter goes on to its release. It is the record the "it was only a handjob" beats read against the scenario's `cheatingLine`, so the state can say truthfully that they have been sexual while the characters argue about what it means (`POST-CROSSING-PLAN` §2.1). Written with `crossed`, at the same moment and for the same pair; nothing in the prose states it and no character perceives the fact itself.

## Source
- generated: POST-CROSSING-PLAN.md (section 2, the facts)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"what","type":"Tag","required":true,"values":["manual","oral","penetrative"]}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one sexual-contact per pair at the first genital contact (manual, oral or penetrative), whether or not the encounter finishes, and never a second one for the same pair. A gaze, a kiss, a clothed touch or a naked grind is not a genital contact."}
```
