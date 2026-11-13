---
kind: FactType
entryId: excuse-cover
scope: Global
title: excuse-cover
---

## Description
A character gives a false reason for their absence, mood, or a trace: an invented errand, a tiredness that is not real, a story that covers the affair. Not a true explanation, and not a refusal to explain.

## Source
- legacy: RPThemeSemanticEventMappings#35123ECEBFCB48A8C13FE8F9D1F02EF5 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#4F716A7D78A3A959BEC5EDB692AB3F17 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#63CFE3A0D94469B7A4B410320B8D3F8B (excuse-cover)
- legacy: RPThemeSemanticEventMappings#682827B693A5F1F7C6F8F2430CF8A00D (excuse-cover)
- legacy: RPThemeSemanticEventMappings#C2C7CD240CC39FA2AEAA6355C7DA7859 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#E91324BF28B75CCD9CE3D2C6939C0029 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#FDCB1FFC57FBCEECF1DA433039FA4DF2 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#b8100666e7d343668b112abcfa1c3bb8 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#d50e535542064ff5a69a9475a06d964e (excuse-cover)
- legacy: RPThemeSemanticEventMappings#dd2ba2dc2f434ab299ec50b1bc64ff9f (excuse-cover)
- legacy: RPThemeSemanticEventMappings#ex-sem-6 (excuse-cover)
- legacy: RPThemeSemanticEventMappings#exv2-sem-6 (excuse-cover)
- legacy: RPThemeSemanticStatMappings#0644868A78D5EBDE05AB8A21AD0E76D2 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#158759273EB27C11A538DFA6EAC440CB (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#33b2575d161c4ebeaa4de9bb507bff6a (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#48b0207a7f5a46ff93db9990e47ea8ee (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#5169AD1C7E40321891B30C282D9E02C5 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#6F686F0199400101238BD3187EDDC60E (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#82DC3D76E5E26AA7979674C17AAC9BCE (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#D151F91FA702CE3A680DFDDB564E7DAA (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#e3ee40384cf74d549637d5cc0a8ffbf5 (SelfRespect decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -4)","add(agent(a).disposition.selfRegard, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character gives a false reason for their absence, mood, or a trace: an invented errand, a tiredness that is not real, a story that covers the affair. Not a true explanation, and not a refusal to explain."}
```
