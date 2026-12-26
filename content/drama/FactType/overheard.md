---
kind: FactType
entryId: overheard
scope: Global
title: Someone heard what they should not have
---

## Description
Someone says too much and ANOTHER named person hears it: `a` is the speaker, `by` is the hearer, `what` is what they heard. An overheard line with nobody named is not this fact. `what` quotes the words heard; when a name is spoken, it names whose name it is.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"by","type":"Agent","required":true},{"name":"what","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when someone says too much and ANOTHER named person hears it: a is the speaker, by is the hearer, what is what they heard. Name the hearer - a line 'heard by someone' with nobody named is not this fact. For what, quote the words heard; when a name is spoken, name the person the name belongs to (for example 'Ken's name'), not the speaker or the hearer; do not write 'her name' when the spoken name is the hearer's."}
```
