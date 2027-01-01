---
kind: FactType
entryId: facilitated
scope: Global
title: He made it happen
---

## Description
The husband acted to bring the night about: `a` is the husband, `b` who it was for (the role label `wife`), `what` one of `stay-the-night` / `retire-early` / `give-the-room` / `encourage-him` / `look-away` / `arrange-to-watch` / `ask-for-it`, and `mode` how he did it (`suggested` / `arranged` / `watched` / `asked` / `no-watch`). `no-watch` is the encounter-scoped compersion marker: it excludes `conceal.watcher.*` and `watch.*` for that encounter. It is HIS record: the wife does not perceive the fact, because whether she knows he wants it is the `encouragement-known` belief.

## Source
- generated: HUSBAND-DISPOSITION (2026-11-21 facilitated)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Text","required":true},{"name":"what","type":"Text","required":true},{"name":"mode","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The facilitate.* beats write it (channel Private), the cuckold family\u0027s own disclosure (humiliate.admit-it) writes it too, and the husband is the only agent it names. what is one of stay-the-night | retire-early | give-the-room | encourage-him | look-away | arrange-to-watch | ask-for-it | admit-it; mode is suggested | arranged | watched | asked | no-watch. It is not a discovery and it is not proof: it records what HE did, not what she knows."}
```
