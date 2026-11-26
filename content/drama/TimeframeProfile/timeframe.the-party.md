---
kind: TimeframeProfile
entryId: timeframe.the-party
scope: Global
title: The Party timeframe
---

## Description
Day 0 early evening (19:00) to day 1 late morning (11:00), closing at the end: one night, one chapter. The night's HORIZON is the breakfast slot (07:00): when the clock reaches it the engine takes the closing storylet, so the night ends at breakfast rather than playing on to the span end with nothing left on the timetable. The intensity envelope permits rungs 1-2 while the party fills, up to 4 through the evening, every rung through the night, and back to 1-2 in the morning; it permits and never commands.

## Source
- generated: CONTENT-S2.md (TimeframeProfile timeframe.the-party)

## Payload
```json
{"start":{"dayIndex":0,"minuteOfDay":1140},"spanMinutes":960,"endBehavior":"Close","intensityEnvelope":[{"fromFraction":0,"toFraction":0.125,"maxRung":2},{"fromFraction":0.125,"toFraction":0.5,"maxRung":4},{"fromFraction":0.5,"toFraction":0.8125,"maxRung":5},{"fromFraction":0.8125,"toFraction":1,"maxRung":2}],"historyWindow":{"steps":12,"hours":6},"chapterUnit":"night","days":1}
```
