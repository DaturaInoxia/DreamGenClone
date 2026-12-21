---
kind: FactType
entryId: lied
scope: Global
title: lied
---

## Description
A character tells a lie about something that matters: the affair, where they were, who they were with. Not a social fib, a joke, or a lie of omission.

## Source
- generated: CONTENT-S2.md (section 3.2 lied)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":[],"influence":[{"perceiver":"b","effects":["believe(perceiver, fact(\u0027lied\u0027, {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: \u0027\u0027)"]}],"milestoneCandidate":true,"extractionHint":"A character tells a lie about something that matters: the affair, where they were, who they were with. Not a social fib, a joke, or a lie of omission."}
```
