---
kind: FactType
entryId: alibi
scope: Global
title: The cover story
---

## Description
What she tells her husband when he asks where she was: the story the affair runs on. `a` is the wife (the one whose account it is), `b` the husband (the one who is told), `what` the story itself. It is the fact the suspicion loop reads: evidence that contradicts this story (`evidence-found`, `asked`, a second, different cover story) writes a `suspected`, and the third contradiction turns the pattern into record. Not a mention of where she was, and not a lie about something that does not matter.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (the fact the theme family writes and the other side reads)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"what","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"She gives her husband a false account of where she was or who she was with, in answer to his question: a story the affair needs him to believe. Not a mention of her evening, and not a lie about something that does not matter."}
```
