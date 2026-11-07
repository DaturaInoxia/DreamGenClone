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
{"scope":"Global","kind":"Tag","tags":["same-sex"],"predicate":null,"lexicon":null}
```
