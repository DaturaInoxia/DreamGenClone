---
kind: Storylet
entryId: after.terms
scope: Global
title: Aftermath: The new terms of the marriage
---

## Description
What the night permits, said out loud: his acceptance has reached the stance ladder's terms band (40) or his compersion is at the glad threshold, so the two of them can name what the marriage now allows â€” who she may have, what he may watch, what they will not do again. It writes the permission fact a later night can read, and it is the beat that leaves the marriage CHANGED rather than merely survived.

## Source
- generated: EROTIC-ARC PHASE 2 (2026-12-02) (the aftermath family's terms beat)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.acceptance \u003E= 0","strength":"1 \u002B agent(husband).disposition.acceptance"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and present(wife) and present(husband) and together(husband, wife) and not together(other, wife) and (agent(husband).disposition.acceptance \u003E= 40 or agent(husband).disposition.compersion \u003E= 55) and not exists(fact(\u0027aftermath\u0027, {a: wife, kind: \u0027terms\u0027}))","interest":"clamp(10 \u002B 20 * (agent(husband).disposition.acceptance / 100) \u002B 16 * (agent(husband).disposition.compersion / 100), 0, 44)","tags":["aftermath","agenda:couple-time"],"checks":[],"effects":["fact(\u0027aftermath\u0027, {a: wife, b: husband, kind: \u0027terms\u0027}, channel: \u0027Private\u0027)","fact(\u0027marriage-terms\u0027, {a: wife, b: husband, what: \u0027the new terms\u0027}, channel: \u0027Private\u0027)"],"contract":{"mustInclude":["The new terms of the marriage are said out loud between them: what they may now do, and what they are to each other now that the night has happened \u2014 his conditions and hers, an agreement the page can hold them to."],"mustNot":["a new sexual act beginning (this is the aftermath)","the other man in this room (the beat is the couple\u0027s)","a renegotiation that ends the marriage (this is terms, not divorce)","a discovery or a confession of an affair","male-on-male contact"],"stopCondition":"Stop once the terms have been said out loud by both of them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
