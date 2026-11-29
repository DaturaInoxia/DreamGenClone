---
kind: GenesisRule
entryId: seed.affect.arousal
scope: Global
title: seed.affect.arousal
---

## Description
How aroused she is at the start.

## Source
- generated: CONTENT-S2.md (section 3.16 seed.affect.arousal)

## Payload
```json
{"ruleKind":"AffectSeed","target":"affect.arousal","value":"clamp(25 + (agent(self).sex.libido - 45) * 0.97 + (agent(self).disposition.receptivity - 60) * 0.10 - (agent(self).disposition.attachment - 40) * 0.05, 12, 90)","predicate":null,"code":null,"message":null,"resolutions":null}
```
