---
kind: GenesisRule
entryId: seed.affect.tension
scope: Global
title: seed.affect.tension
---

## Description
How tense she is at the start.

## Source
- generated: CONTENT-S2.md (section 3.16 seed.affect.tension)

## Payload
```json
{"ruleKind":"AffectSeed","target":"affect.tension","value":"clamp(10 + agent(self).disposition.conscience * 0.30 + agent(self).disposition.attachment * 0.30 + agent(self).disposition.boundaryFirmness * 0.20, 5, 95)","predicate":null,"code":null,"message":null,"resolutions":null}
```
