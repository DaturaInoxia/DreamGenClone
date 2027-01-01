---
kind: ReasonDefinition
entryId: reason.husband.compersion
scope: Global
title: reason.husband.compersion
---

## Description
Her happiness without an audience: he gave them the room or looked away and does not need to watch.

## Source
- decision: D-621 Slice 3 (R7; husband-side D-618 reason track)

## Payload
```json
{"subjectRole":"husband","entry":"exists(fact('facilitated', {a: husband, mode: 'no-watch'})) or exists(fact('witness-response', {a: husband, response: 'does-not-care'}))","exit":"agent(self).disposition.compersion < 30","progress":[{"factTypeId":"facilitated","condition":"mode == 'no-watch'","amount":"8"},{"factTypeId":"witness-response","condition":"response == 'does-not-care'","amount":"2"}],"driftPerHour":"0"}
```
