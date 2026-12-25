---
kind: Storylet
entryId: display.multi-viewer
scope: Global
title: Display: She lets both men watch
---

## Description
The wife makes one deliberate display while at least two men can see it. Each viewer's display response is independent, and a taken display is not contact consent.

## Source
- operator-approved: D-527 Phase 6 minimal participant and join-content migration

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"AtLeast","min":2,"max":null,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2)","interest":"1","tags":["agenda:display","content:display"],"checks":[],"effects":["fact('displayed', {a: wife, b: other, what: 'a deliberate display', deniability: 'unmistakable', aim: 'direct'}, channel: 'Private')","fact('displayed', {a: wife, b: other2, what: 'a deliberate display', deniability: 'unmistakable', aim: 'direct'}, channel: 'Private')","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(agent(other2).need.sexual, 4)","add(agent(other2).drive.pursuit, 2)"],"contract":{"mustInclude":["Describe one display by the wife that both bound viewers can see.","Treat each viewer's response as a separate event; a taken display creates no contact consent and no response debt for another viewer."],"mustNot":["one viewer's response being attributed to the other","either viewer initiating contact solely because he saw the display","the display being treated as an intimate act"],"stopCondition":"Stop after the display and the independently resolved viewer responses.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":5},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[]}
```
