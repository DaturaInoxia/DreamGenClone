---
kind: GenesisRule
entryId: seed.affect.thrill
scope: Global
title: seed.affect.thrill
---

## Description
How thrilled she is at the start.

## Source
- generated: CONTENT-S2.md (section 3.16 seed.affect.thrill)

## Payload
```json
{"ruleKind":"AffectSeed","target":"affect.thrill","value":"clamp(5 + agent(self).disposition.exhibitionism * 0.35 + agent(self).disposition.receptivity * 0.25 - agent(self).disposition.conscience * 0.20, 5, 95)","predicate":null,"code":null,"message":null,"resolutions":null}
```
