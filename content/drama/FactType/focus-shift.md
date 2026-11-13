---
kind: FactType
entryId: focus-shift
scope: Global
title: focus-shift
---

## Description
A character's attention and focus shift away from their partner.

## Source
- legacy: RPThemeSemanticEventMappings#0E2CEB81A4D06E96DAC341EC9E77196E (focus-shift)
- legacy: RPThemeSemanticEventMappings#344d6b28738842e79e48bd085828b9b1 (focus-shift)
- legacy: RPThemeSemanticEventMappings#3938AED273D82EA6F9FC649C0EE4445F (focus-shift)
- legacy: RPThemeSemanticEventMappings#6D61635212AB3EE37B7FD9F63863E6B2 (focus-shift)
- legacy: RPThemeSemanticEventMappings#79665A9F5181047958297CE3E6D9E7A0 (focus-shift)
- legacy: RPThemeSemanticEventMappings#79e0b0f3f45a4269b586c8678226dbb1 (focus-shift)
- legacy: RPThemeSemanticEventMappings#A5DEFD17164FEE17EA3BB74E9C938C9F (focus-shift)
- legacy: RPThemeSemanticEventMappings#AF4EB484931B81A98AB12129B0A33A52 (focus-shift)
- legacy: RPThemeSemanticEventMappings#F5DD1D6935EF93E6CC792A4560567F38 (focus-shift)
- legacy: RPThemeSemanticEventMappings#c845411010454de2867e574ff0b906b3 (focus-shift)
- legacy: RPThemeSemanticEventMappings#ex-sem-1 (focus-shift)
- legacy: RPThemeSemanticEventMappings#exv2-sem-1 (focus-shift)
- legacy: RPThemeSemanticStatMappings#2295AD5C9B13757A616794AEBFF390A7 (Dominance decrease)
- legacy: RPThemeSemanticStatMappings#6babb4c9324e4b3a8076c665a493a0e5 (Desire increase)
- legacy: RPThemeSemanticStatMappings#91982484C9A7F079DA45174E08F6E01A (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#F3F3EB5D3B78E161380BABB48A84EF7D (Desire increase)
- legacy: RPThemeSemanticStatMappings#FF1F05CAC61B118F103DDF0BE8A7B6A8 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-1 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-2 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#exv2-stm-1 (Desire increase)
- legacy: RPThemeSemanticStatMappings#exv2-stm-2 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#f20b3c47d16346f9a8277b68dc518f52 (Dominance decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.assertiveness, -3)","add(agent(a).sex.libido, 2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character\u0027s attention and focus shift away from their partner."}
```
