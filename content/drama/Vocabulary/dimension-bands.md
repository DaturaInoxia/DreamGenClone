---
kind: Vocabulary
entryId: dimension-bands
scope: Global
title: Dimension bands
---

## Description
The writer-facing words for the ten agent dimensions that drive prose (D-169, 2026-12-04). The state keeps its 0-100 numbers and AgentPolicy keeps reading them numerically; this list exists only so the writer prompt can say "about to break" instead of "need.climax 75.75". Three bands per dimension on the engine's one partition (low < 34, mid 34-66, high >= 67, FINISH-SYSTEM-DESIGN B.6). The words describe a state to match, never an action or a beat. Two entries are read through their trait's own meaning, not the bare number: boundaryFirmness LOW is almost no boundary and conscience LOW is little conscience, so their low words are the unguarded ones.

## Source
- generated: D-169-writer-facing-band-lexicon (2026-12-04)

## Payload
```json
{"listId":"dimension-bands","entries":[{"key":"agent.need.climax","label":"Need to come","description":"low: banked | mid: urgent | high: about to break"},{"key":"agent.need.sexual","label":"Sexual need","description":"low: cool to it | mid: warm and wanting | high: an appetite past patience"},{"key":"agent.need.novelty","label":"Need for novelty","description":"low: content with the usual | mid: restless | high: bored of everything known"},{"key":"agent.affect.arousal","label":"Arousal","description":"low: cold to it | mid: warm and rising | high: turned on past hiding"},{"key":"agent.affect.guilt","label":"Guilt","description":"low: clean of it | mid: a nagging weight | high: guilt above everything"},{"key":"agent.disposition.boundaryFirmness","label":"Boundary firmness (low means almost no boundary)","description":"low: no boundary left | mid: porous | high: a wall kept up"},{"key":"agent.disposition.conscience","label":"Conscience (low means little conscience)","description":"low: nothing in the way | mid: a conscience that tugs | high: held back by conscience"},{"key":"agent.disposition.riskTolerance","label":"Risk tolerance","description":"low: no appetite for risk | mid: open to a chance | high: drawn to the risk"},{"key":"agent.disposition.attentiveness","label":"Attentiveness","description":"low: not noticing | mid: half-noticing | high: alert to every shift"},{"key":"agent.drive.pursuit","label":"Pursuit drive","description":"low: no chase in it | mid: steady pursuit | high: the chase is everything"}]}
```
