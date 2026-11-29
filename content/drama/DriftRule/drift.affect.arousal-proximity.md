---
kind: DriftRule
entryId: drift.affect.arousal-proximity
scope: Global
title: drift.affect.arousal-proximity
---

## Description
Arousal rises while she is under sustained exposure to the other man.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.affect.arousal-proximity)

## Payload
```json
{"owner":"Agent","applies":"since(fact(\u0027advance-refused\u0027, {a: self, beat: \u0027agenda:keep-distance\u0027}), none: 9999) \u003c= 240 or since(fact(\u0027tension-spike\u0027, {a: self}), none: 9999) \u003c= 240 or since(fact(\u0027forbidden-touch\u0027, {a: self}), none: 9999) \u003c= 240 or since(fact(\u0027desire-spoken\u0027, {a: self}), none: 9999) \u003c= 240 or since(fact(\u0027advance-refused\u0027, {b: self, beat: \u0027agenda:keep-distance\u0027}), none: 9999) \u003c= 240 or since(fact(\u0027tension-spike\u0027, {b: self}), none: 9999) \u003c= 240 or since(fact(\u0027forbidden-touch\u0027, {b: self}), none: 9999) \u003c= 240 or since(fact(\u0027desire-spoken\u0027, {b: self}), none: 9999) \u003c= 240","perHour":["add(agent(self).affect.arousal, 7)"]}
```
