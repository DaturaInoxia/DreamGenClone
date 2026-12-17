---
kind: FactType
entryId: display-response
scope: Global
title: The husband's display response
---

## Description
The display witness's record of the husband's side of a display: `a` is the husband, `what` the display storylet, `perception` sees/misses, `knowledge` miss/explains-away/knows, `response` one of misses, explains-away, pretends, thrills, does-not-care, confront-later or participate-later, `drive` the reading that decided it, `reading` its value, and `risk`/`thrill` the wife's believed-proximity reading.

## Source
- generated: DISPLAY EXPOSURE Slice 1 (2026-12-15) (the display witness's own response record; written on the Private channel with only the husband named)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"what","type":"Text","required":true},{"name":"perception","type":"Text","required":true},{"name":"knowledge","type":"Text","required":true},{"name":"response","type":"Text","required":true},{"name":"drive","type":"Text","required":true},{"name":"reading","type":"Number","required":true},{"name":"risk","type":"Number","required":true},{"name":"thrill","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes the husband\u0027s display perception, knowledge and response; the fact names only the husband, so the wife does not perceive his side of it."}
```
