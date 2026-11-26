---
kind: BoundaryRule
entryId: boundary.no-same-sex
scope: Global
title: No same-sex content
---

## Description
No same-sex content: all sexual and romantic content is strictly heterosexual; physical contact between male characters is limited to non-sexual, platonic gestures.

## Source
- corpus: SystemPrimerSlot.cs#no-same-sex (prompt primer global hard constraint)

## Payload
```json
{"scope":"Global","kind":"Tag","tags":["same-sex"],"predicate":null,"lexicon":["kiss","kissed","kisses","kissing","mouth on","mouth against","mouth met","mouths met","lips on","lips against","lips met","lips pressed","tongue on","tongue against","tongues met","caress","caressed","fondle","fondled","grope","groped","groping","ground against"],"clause":"any contact or kiss between two men; a man\u0027s mouth on another man\u0027s mouth or body","sex":"same"}
```
