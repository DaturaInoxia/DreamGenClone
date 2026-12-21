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
{"owner":"Agent","applies":"since(fact(\u0027intimacy-step\u0027, {a: self}), none: 9999) \u003E= 60 and since(fact(\u0027intimacy-step\u0027, {b: self}), none: 9999) \u003E= 60 and since(fact(\u0027forbidden-touch\u0027, {a: other, b: self}), none: 9999) \u003E= 60 and since(fact(\u0027forbidden-touch\u0027, {a: self, b: other}), none: 9999) \u003E= 60 and agent(self).affect.arousal \u003E 5","perHour":["add(agent(self).affect.arousal, -2)"]}
```
