---
kind: ReasonDefinition
entryId: reason.permission
scope: Global
title: reason.permission
---

## Description
She feels permitted: he cleared the room and wants this without saying it.

## Source
- generated: D-613-HUSBAND-ALIGNMENT-SCALING-PLAN.md (section 3.5; D-618 runtime reason evaluation)

## Payload
```json
{"subjectRole":"wife","entry":"exists(fact('facilitated', {a: husband, b: 'wife'}))","exit":"agent(self).disposition.conscience >= 60","progress":[{"factTypeId":"facilitated","condition":null,"amount":"8"},{"factTypeId":"opportunity-change","condition":null,"amount":"6"}],"driftPerHour":"0"}
```
