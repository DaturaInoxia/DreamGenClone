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
{"scope":"Global","kind":"Tag","tags":["same-sex"],"predicate":null,"lexicon":["his mouth on","his lips on","his tongue on","his mouth against","his lips against","his tongue against","he kissed him","he kissed his","he was kissing him","his kiss","his lips met","he groped him","he fondled him","he caressed him"],"clause":"any contact or kiss between two men; a man\u0027s mouth on another man\u0027s mouth or body","sex":"same"}
```
