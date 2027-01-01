---
kind: ReasonDefinition
entryId: reason.husband.voyeur
scope: Global
title: reason.husband.voyeur
---

## Description
His own goal: he has seen the public surface and wants to watch, or he has arranged a covert watch.

## Source
- decision: D-621 Slice 3 (R7; husband-side D-618 reason track)

## Payload
```json
{"subjectRole":"husband","entry":"agent(self).disposition.voyeurism >= 45 and (exists(fact('witness-response', {a: husband, perception: 'sees'})) or exists(fact('witness-response', {a: husband, perception: 'heard'})) or exists(fact('facilitated', {a: husband, mode: 'watched'})) or exists(fact('watch-response', {a: husband})))","exit":"agent(self).disposition.voyeurism < 20 or exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'}))","progress":[{"factTypeId":"witness-response","condition":"perception != 'misses'","amount":"3"},{"factTypeId":"facilitated","condition":"mode == 'watched'","amount":"8"},{"factTypeId":"observed-interaction","condition":"kind == 'departure'","amount":"5"}],"driftPerHour":"0"}
```
