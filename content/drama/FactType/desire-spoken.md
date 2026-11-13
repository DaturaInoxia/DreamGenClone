---
kind: FactType
entryId: desire-spoken
scope: Global
title: desire-spoken
---

## Description
A character says out loud that they want someone or something sexual: names the desire, asks for it, admits it in words. Not a look, a touch, or an implication.

## Source
- legacy: RPThemeSemanticEventMappings#01CCDEC6E9CE1BE733265D170A3FB66E (desire-spoken)
- legacy: RPThemeSemanticEventMappings#07a12c834ba34e2491fee6d459697522 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#1ED22049BED3A5C3AE1A6717F94A7113 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#50205DFF4C6D3E4FF2ED64760515AD83 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#7BA92CF18A9D77EE62F23EAF8700A500 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#8d2684ee8f334034b9424b235d621e32 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#9A89BE146FE0203E67C5550D57939CAD (desire-spoken)
- legacy: RPThemeSemanticEventMappings#C1D8796B8370FEA67E4C8BD4DC4C79D3 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#DAB2A98D0D0C2F3674EFDE71BA596ECC (desire-spoken)
- legacy: RPThemeSemanticEventMappings#ex-sem-3 (desire-spoken)
- legacy: RPThemeSemanticEventMappings#f07bd33f8000476495d81ad0b7b19fac (desire-spoken)
- legacy: RPThemeSemanticStatMappings#08b3b76dfb004e93b00b314c95f9ee5f (Desire increase)
- legacy: RPThemeSemanticStatMappings#0d0021c65ee84c2995b4352e8815b124 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#49572044E77A5E7D4D4763B71E7A59E4 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#4FB22590A0D62F5DB3557D4EA96568E6 (Desire increase)
- legacy: RPThemeSemanticStatMappings#5C633955A918C6AD93F17DF0650D921E (Desire increase)
- legacy: RPThemeSemanticStatMappings#68EEF3BEDFAFEB6666719C7E0DD93B1F (Desire increase)
- legacy: RPThemeSemanticStatMappings#793179BCD90C3217F39CFDA84C189553 (Desire increase)
- legacy: RPThemeSemanticStatMappings#8028d17ce0744a8290590b0a88634a17 (Desire increase)
- legacy: RPThemeSemanticStatMappings#8E7AFCF134DBF4D40EEA25034874FC63 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#8F78D8B4959C9E24DDAFCF9CD90F53DE (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#A1797A99DA11ABBFD63FC973C306EB04 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#A88C5BB96FFBE91A2C6486BCFC030D97 (Desire increase)
- legacy: RPThemeSemanticStatMappings#E878BE829F9462DB6D2CA74116E59910 (Desire increase)
- legacy: RPThemeSemanticStatMappings#EBDEE83AD6668B2C29B8FCFE4BF64F6F (Desire increase)
- legacy: RPThemeSemanticStatMappings#EC95D50B57BA9AC2ABA797634E561582 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#d9992f7c8e714afeb06b43134d30324c (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-5 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ff3588c90cd44b2584a468fc3eae6d6d (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 1)","add(agent(a).disposition.impulseControl, -1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character says out loud that they want someone or something sexual: names the desire, asks for it, admits it in words. Not a look, a touch, or an implication."}
```
