---
kind: FactType
entryId: lying-to-husband
scope: Global
title: lying-to-husband
---

## Description
A character tells the husband a direct lie about the affair or her whereabouts, and he does not see through it. Not a lie of omission, and not a lie told to someone else.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-lying-to-husband (lying-to-husband)
- legacy: RPThemeSemanticStatMappings#ow-st-lying-to-husband (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character tells the husband a direct lie about the affair or her whereabouts, and he does not see through it. Not a lie of omission, and not a lie told to someone else."}
```
