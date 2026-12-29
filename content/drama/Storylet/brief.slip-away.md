---
kind: Storylet
entryId: brief.slip-away
scope: Global
title: She slips away from the group
---

## Description
She leaves the room the party is in without saying where she is going, and the other man is the one who is there when she stops walking. Visual and social: nobody touches anybody.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/slip-away)
- decision: D-591 (operator: *"the route beat must satisfy the advance gate itself"*. The route opens the encounter (D-590), so it must also unlock the ladder its encounter then needs. The beat writes `wife-desire-other` and `desire-spoken` â€” the pair's advance gate â€” because the ladder acts admit only `crossed`, or this pair plus a spoken desire. `crossed` is not it: that fact is written at the pair's first genital contact and "never for a pair that only flirted", so the route cannot claim it before any contact.)

- decision: D-590d (operator: the route beat opens the encounter. The slip family was a per-NIGHT one-shot, so a night whose first encounter closed got no second one - the divergence night's baseline ran 37 beats with no encounter after head 11. The gate is now per ENCOUNTER: the route is available whenever the pair have no scene open.)
- decision: D-595 (2026-12-28, session 3378374a: rebalanced onto the 0-100 route scale with arousal and crossed lift so brief.slip-away competes with cover.pair.take as an encounter opener)
- decision: D-596 (2026-12-28, session 8a766ef2 beat 3: requires at least one played pre-encounter lead-up fact — displayed, courted, advance-started, desire-spoken, crossed, or intimacy-step — so the encounter route cannot jump in before pre-encounter steps)
- decision: D-598 (2026-12-28, session df82e9a6 step 2-3: pre-encounter requirement moved to `StoryletSelector.ApplyRouteOpenerPreEncounterGate` on Engine-proven post-close pre-encounter moves with no unpaid display debt)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty \u003E= 0","strength":"max(1 \u002B agent(wife).need.novelty, agent(wife).affect.arousal)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and count(fact(\u0027scene-open\u0027, {a: wife, b: other})) \u003C= count(fact(\u0027scene-close\u0027, {a: wife, b: other}))","interest":"clamp(15 \u002B 25 * (agent(wife).affect.arousal / 100) \u002B 20 * (agent(wife).affect.thrill / 100) \u002B 15 * (agent(wife).need.novelty / 100) \u002B (exists(fact(\u0027crossed\u0027, {a: wife, b: other})) ? 25 : 0), 0, 100)","tags":["content:route","agenda:conceal","theme:brief-disappearance","content:relocation"],"checks":[],"effects":["fact(\u0027slipped-away\u0027, {a: wife, b: other, how: \u0027unnoticed\u0027}, channel: \u0027Public\u0027)","fact(\u0027wife-desire-other\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["She leaves the room the party is in without explaining it; the noise of the party stays behind her and she stops in {place}, which is quiet and empty; the other man is there, or arrives.","She tells him she wants him - the line is on the page, in her own words, and it is the reason she came. She does not explain where she has been or who she is leaving."],"mustNot":["physical contact between her and the other man","undressing","the husband noticing her go","any climax or sexual act"],"stopCondition":"Stop when she is away from the group and the room is behind her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-if-needed"}
```
