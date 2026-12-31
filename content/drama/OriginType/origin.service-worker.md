---
kind: OriginType
entryId: origin.service-worker
scope: Global
title: A service worker
---

## Description
B-193 section 5 origin type 'origin.service-worker': access high, familiarity low, stakes low; leaks through schedule, neighbors.

## Source
- generated: B-193-DESIGN-SPEC.md (section 5 origin.service-worker)

## Payload
```json
{"ranges":{"access":{"min":70,"max":90},"familiarity":{"min":10,"max":30},"stakes":{"min":10,"max":30},"trustWithHusband":{"min":10,"max":30},"closenessWithHusband":{"min":0,"max":0},"power":null},"discoveryChannels":["schedule","neighbors"],"impliedRelations":[],"backstoryFacts":[],"writerNote":"He works in the area and they know him by sight \u2014 a familiar service face, not a friend."}
```
