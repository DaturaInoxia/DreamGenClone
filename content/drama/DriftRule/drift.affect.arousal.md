---
kind: DriftRule
entryId: drift.affect.arousal
scope: Global
title: drift.affect.arousal
---

## Description
Arousal fades when nothing sustains it. The fade is suppressed for 60 minutes after an intimacy-step involving the agent as either partner (a or b), so the other man does not decay during an open encounter (D-498).

## Source
- generated: CONTENT-S2.md (section 3.6 drift.affect.arousal)

## Payload
```json
{"owner":"Agent","applies":"true","perHour":["add(agent(self).affect.arousal, -0.15 * (agent(self).affect.arousal - (5 + 0.33 * agent(self).sex.libido + 0.30 * agent(self).disposition.receptivity - 0.10 * agent(self).disposition.attachment)))"]}
```
