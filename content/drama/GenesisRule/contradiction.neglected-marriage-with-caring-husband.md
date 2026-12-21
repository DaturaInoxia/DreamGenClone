---
kind: GenesisRule
entryId: contradiction.neglected-marriage-with-caring-husband
scope: Global
title: contradiction.neglected-marriage-with-caring-husband
---

## Description
The marriage reads as neglected while the husband is highly attentive; those pull against each other.

## Source
- generated: CONTENT-S2.md (section 3.16 contradiction.neglected-marriage-with-caring-husband)

## Payload
```json
{"ruleKind":"Contradiction","target":null,"value":null,"predicate":"agent(cast.role(\u0027husband\u0027)).disposition.attentiveness \u003E= 95 and couple(cast.role(\u0027wife\u0027), cast.role(\u0027husband\u0027)).intimacy.satisfaction(cast.role(\u0027wife\u0027)) \u003C= 5","code":"GEN-W01","message":"The marriage reads as neglected while the husband is highly attentive; those pull against each other.","resolutions":["Keep it - people are contradictory, and this is the interesting version.","Raise the marriage satisfaction so the neglect is about something else.","Lower the husband\u0027s attentiveness so the neglect is earned."]}
```
