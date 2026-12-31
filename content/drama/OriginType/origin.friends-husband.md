---
kind: OriginType
entryId: origin.friends-husband
scope: Global
title: A friend of both
---

## Description
B-193 section 5 origin type 'origin.friends-husband': access mid, familiarity mid, stakes high; leaks through his-wife, mutual-friends.

## Source
- generated: B-193-DESIGN-SPEC.md (section 5 origin.friends-husband)

## Payload
```json
{"ranges":{"access":{"min":35,"max":65},"familiarity":{"min":35,"max":65},"stakes":{"min":70,"max":90},"trustWithHusband":{"min":35,"max":65},"closenessWithHusband":{"min":35,"max":65},"power":null},"discoveryChannels":["his-wife","mutual-friends"],"impliedRelations":[{"label":"His wife","relation":"her-friend"}],"backstoryFacts":[],"writerNote":"They are friends through the husband\u0027s own circle \u2014 they already know each other; do not stage a first introduction."}
```
