---
kind: FactType
entryId: commitment-settled
scope: Global
title: The promise was answered
---

## Description
An open commitment reached an outcome: `a` is the person who owed it, `b` the person it was promised to (when the promise named one), `what` the promise in a few words, and `outcome` is `kept`, `kept-early` (taken before its time, which still settles it), `broken` (the prose showed it fail), `superseded` (a later beat made it moot) or `lapsed` (it came and went unremarked). Settling is what stops a promise being raised forever; a settled commitment is closed for selection, the contract and the closing alike. One settlement closes the oldest open commitment of the pair it names.

## Source
- generated: B-170 D-161 Â§6 B1/B3 (2026-12-02)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":false},{"name":"what","type":"Text","required":false},{"name":"outcome","type":"Tag","required":true,"values":["kept","kept-early","broken","superseded","lapsed"]},{"name":"why","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when the page shows an appointment or promise reaching an outcome: honoured (kept), taken early (kept-early - the pair could not wait, and the standing time no longer stands), broken (broken), made moot by a later beat (superseded), or come and gone unremarked (lapsed). Name the person who owed it in a and the person it was promised to in b. Do not report a settlement for a promise that is still standing."}
```
