---
kind: CharacterDefinition
entryId: char.party-husband
scope: Global
title: char.party-husband
---

## Description
The husband: the session persona, controllable by the engine or the operator (B-193 section 3.1).

## Source
- generated: CONTENT-S2.md (section 3.15 char.party-husband)

## Payload
```json
{"identity":{"source":"Persona","ref":"51923303-fe6a-4e65-a657-bfa1b5995f71"},"presets":{"personality":{"options":[{"presetId":"husband.caring","weight":1},{"presetId":"husband.controlling","weight":1},{"presetId":"husband.inexperienced","weight":1},{"presetId":"husband.resentful","weight":1},{"presetId":"husband.distracted","weight":1},{"presetId":"husband.oblivious","weight":1},{"presetId":"husband.confident","weight":1},{"presetId":"husband.watchful","weight":1}]},"sexualSelf":{"options":[{"presetId":"sexself.low-libido","weight":1},{"presetId":"sexself.balanced","weight":1},{"presetId":"sexself.high-libido","weight":1}]},"circumstance":null},"narrow":null,"hardLimits":[],"statedFacts":[],"voice":"Attentive where he can be, elsewhere when it matters."}
```
