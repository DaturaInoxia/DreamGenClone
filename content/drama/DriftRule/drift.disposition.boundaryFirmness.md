---
kind: DriftRule
entryId: drift.disposition.boundaryFirmness
scope: Global
title: drift.disposition.boundaryFirmness
---

## Description
Sustained exposure to the other man slowly lowers the line she has drawn.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.disposition.boundaryFirmness)

## Payload
```json
{"owner":"Agent","applies":"since(fact(\u0027advance-refused\u0027, {a: self, beat: \u0027agenda:keep-distance\u0027}), none: 9999) \u003C= 240 or since(fact(\u0027tension-spike\u0027, {a: self}), none: 9999) \u003C= 240 or since(fact(\u0027forbidden-touch\u0027, {a: other, b: self}), none: 9999) \u003C= 240 or since(fact(\u0027forbidden-touch\u0027, {a: self, b: other}), none: 9999) \u003C= 240 or since(fact(\u0027desire-spoken\u0027, {a: other, b: self}), none: 9999) \u003C= 240 or since(fact(\u0027desire-spoken\u0027, {a: self, b: other}), none: 9999) \u003C= 240","perHour":["add(agent(self).disposition.boundaryFirmness, -1)"]}
```
