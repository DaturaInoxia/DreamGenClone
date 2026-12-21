---
kind: FactType
entryId: planned
scope: Global
title: A future was promised
---

## Description
Someone proposed or accepted a FUTURE meeting, with a concrete `when` (after the party, next week, when her husband is away) and optionally `what`. "Sometime" is not a when. It is established by the words that make the appointment, not by the meeting occurring: a deferred answer with a time named IS the appointment.

## Source
- generated: B-170 OM-FAMILY-DESIGN / SESSION 4b579265 B5 (2026-11-28)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":false},{"name":"when","type":"Text","required":true},{"name":"what","type":"Text","required":false},{"name":"horizon","type":"Tag","required":true,"values":["soon","later-tonight","tomorrow"]},{"name":"importance","type":"Tag","required":true,"values":["critical","major","minor"]}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when someone proposes or accepts a FUTURE meeting, with a concrete when (after the party, next week, when her husband is away, at the hotel on Thursday). This INCLUDES a deferred acceptance - a time named as the later answer to a demand or an invitation ('ask me at two in the morning when the punch has done its work', 'come to me after the music stops'). 'Sometime' and 'soon' are not a when, and a wish is not a plan. The appointment is established when the words make it: the meeting itself does not have to happen on this page, and 'not now, at two' is an appointment with a when. Always report horizon (soon = within the hour, later-tonight = later this evening, tomorrow = the next day) and importance (critical = the night turns on it, major = it matters, minor = a small arrangement)."}
```
