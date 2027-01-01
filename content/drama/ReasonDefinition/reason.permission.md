---
kind: ReasonDefinition
entryId: reason.permission
scope: Global
title: reason.permission
---

## Description
She feels permitted: he made the room or the permission wife-perceivable. Covert facilitation (mode watched, encourage-him told only to the other man) never activates or pays this reason.

## Source
- generated: D-613-HUSBAND-ALIGNMENT-SCALING-PLAN.md (section 3.5; D-618 runtime reason evaluation)
- decision: D-621 Slice 3 (R7, G11 covert-leak fix and confrontation exit)

## Payload
```json
{"subjectRole":"wife","entry":"exists(fact('facilitated', {a: husband, b: 'wife', mode: 'arranged'})) or exists(fact('facilitated', {a: husband, b: 'wife', mode: 'no-watch'})) or exists(fact('facilitated', {a: husband, b: 'wife', mode: 'asked'})) or exists(fact('encouragement-known', {a: husband, b: wife})) or exists(fact('husband-stance', {a: husband, b: wife, stance: 'permits', knownToWife: 'true'}))","exit":"agent(self).disposition.conscience >= 60 or exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'})) or exists(fact('husband-stance', {a: husband, b: wife, stance: 'refuses'}))","progress":[{"factTypeId":"facilitated","condition":"(mode == 'arranged' or mode == 'no-watch' or mode == 'asked') and what != 'encourage-him'","amount":"8"},{"factTypeId":"opportunity-change","condition":"why == 'husband-left'","amount":"6"},{"factTypeId":"encouragement-known","condition":null,"amount":"8"},{"factTypeId":"husband-stance","condition":"stance == 'permits' and knownToWife == 'true'","amount":"6"}],"driftPerHour":"0"}
```
