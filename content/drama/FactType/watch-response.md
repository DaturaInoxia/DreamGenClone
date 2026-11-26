---
kind: FactType
entryId: watch-response
scope: Global
title: The watcher's response
---

## Description
The concealed observer's own response to what he just watched: `a` is the watcher, `b` the participant he watched, `response` one of `oblivious` (awareness too low to register it), `confront` (jealousy and tension too high to hold, and he does not care who hears), `join` (the pair's willingness permits and he wants in), `watch` (voyeurism high: watching is the point), or `pretend` (he knows and shows nothing; his belief carries the pretence). `drive` names the dimension that decided it and `reading` its value, so the choice is readable without re-deriving it.

## Source
- generated: SCENE-FRAMING-DESIGN.md (S4 watch-response)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":false},{"name":"response","type":"Text","required":true},{"name":"drive","type":"Text","required":true},{"name":"reading","type":"Number","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes it (channel Backstory) at commit, after a concealed observer witnessed an intimacy-step or a finish: response is oblivious | confront | join | watch | pretend, drive is the dimension that decided it and reading its value. The watch.* beats read it; no character perceives it."}
```
