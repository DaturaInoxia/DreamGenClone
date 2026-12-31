---
kind: OriginType
entryId: origin.neighbor
scope: Global
title: The neighbour
---

## Description
B-193 section 5 origin type 'origin.neighbor': access high, familiarity mid, stakes mid; leaks through neighbors, sightlines.

## Source
- generated: B-193-DESIGN-SPEC.md (section 5 origin.neighbor)

## Payload
```json
{"ranges":{"access":{"min":70,"max":90},"familiarity":{"min":35,"max":65},"stakes":{"min":35,"max":65},"trustWithHusband":{"min":35,"max":65},"closenessWithHusband":{"min":10,"max":30},"power":null},"discoveryChannels":["neighbors","sightlines"],"impliedRelations":[],"backstoryFacts":[],"writerNote":"He is their neighbour \u2014 they see each other around and know each other by sight and name."}
```
