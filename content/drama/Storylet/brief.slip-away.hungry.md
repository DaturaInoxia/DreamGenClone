---
kind: Storylet
entryId: brief.slip-away.hungry
scope: Global
title: She slips away from the group, and she is going to him
---

## Description
She leaves the room the party is in without saying where she is going, and she is already thinking about the man she is walking toward. The hungry register: her appetite is the reason and her body is ahead of her excuses.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/slip-away.hungry)
- decision: D-591 (operator: *"the route beat must satisfy the advance gate itself"*. The route opens the encounter (D-590), so it writes the pair's advance gate - `wife-desire-other` plus `desire-spoken` - which is what the ladder acts admit.)

- decision: D-590d (operator: the route beat opens the encounter. The slip family was a per-NIGHT one-shot, so a night whose first encounter closed got no second one - the divergence night's baseline ran 37 beats with no encounter after head 11. The gate is now per ENCOUNTER: the route is available whenever the pair have no scene open.)
- decision: D-595 (2026-12-28, session 3378374a: rebalanced onto the 0-100 route scale with arousal, libido, and crossed lift so brief.slip-away.hungry competes with cover.pair.take as an encounter opener)
- decision: D-596 (2026-12-28, session 8a766ef2 beat 3: requires at least one played pre-encounter lead-up fact — displayed, courted, advance-started, desire-spoken, crossed, or intimacy-step — so the encounter route cannot jump in before pre-encounter steps)
- decision: D-598 (2026-12-28, session df82e9a6 step 2-3: pre-encounter requirement moved to `StoryletSelector.ApplyRouteOpenerPreEncounterGate` on Engine-proven post-close pre-encounter moves with no unpaid display debt)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual >= 0","strength":"max(1 + agent(wife).need.sexual, agent(wife).affect.arousal)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other})))","interest":"clamp(15 + 30 * (agent(wife).affect.arousal / 100) + 25 * (agent(wife).need.sexual / 100) + 15 * (agent(wife).sex.libido / 100) + (exists(fact('crossed', {a: wife, b: other})) ? 25 : 0), 0, 100)","tags":["content:route","agenda:conceal","theme:brief-disappearance","content:relocation","witness:public-surface"],"checks":[],"effects":["fact('slipped-away', {a: wife, b: other, how: 'slipped'}, channel: 'Public')","fact('wife-desire-other', {a: wife, b: other}, channel: 'Private')","fact('desire-spoken', {a: wife, b: other}, channel: 'Private')","add(agent(wife).affect.thrill, 2)","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["If her husband is present, she gives him a plausible cover for leaving - air, a drink, the bathroom, checking on something - and handles his attention before she goes; she does not simply disappear without explanation.","She leaves the room the party is in — and she is going to him: show her already deciding on the walk, her body ahead of her excuses. The register is hungry: what moves her is appetite, not escape; she is not leaving the party, she is going to a man.","She says what she wants out loud - the line is on the page, in her own words, and it is blunt. She does not confess the truth of where she is going or who she is leaving for."],"mustNot":["physical contact between her and the other man","undressing","any climax or sexual act","the husband's perception decided by the prose instead of the resolved witness clause"],"stopCondition":"Stop when she is away from the group and the room is behind her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null,"relocation":"private-if-needed"}
```
