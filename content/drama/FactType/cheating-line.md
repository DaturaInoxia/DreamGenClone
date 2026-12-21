---
kind: FactType
entryId: cheating-line
scope: Global
title: The scenario's cheating line
---

## Description
The scenario's own answer to "where does cheating begin for this marriage" — `flirt`, `kiss`, `manual`, `oral` or `penetrative` — written once at genesis from the setup's `cheatingLine` field (default `manual`) so the wife's rationalisation and guilt beats can read it. It is the STORY, never a gate: the crossing state is always the first genital contact, and when the line sits higher than what actually happened the state truthfully records the contact while the characters argue about what it means ("it was only a handjob", "I did not cheat"). That tension is a beat, not a contradiction (`POST-CROSSING-PLAN` §2.1).

## Source
- generated: POST-CROSSING-PLAN.md (section 2.1, the crossing line — state vs story)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":null,"args":[{"name":"what","type":"Tag","required":true,"values":["flirt","kiss","manual","oral","penetrative"]}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it once at genesis from the scenario setup's cheatingLine (default manual). No gate reads it; only the wife's rationalisation and guilt beats do."}
```
