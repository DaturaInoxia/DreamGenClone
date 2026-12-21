---
kind: FactType
entryId: near-discovery
scope: Global
title: near-discovery
---

## Description
The affair or a betrayal is nearly exposed: someone almost sees, hears, or walks in on it and the moment passes. Not an actual discovery, and not a risk that exists only in someone's mind. a is the person who nearly found out, b the one nearly caught. `what` is required and names what he almost saw (the act's own words, e.g. "his hand under her dress"); `how` is the evidence: `saw` (he glimpsed them), `heard` (a sound through a wall or a door), `told` (someone said something), or `found-evidence` (a mark, a receipt, a photograph). The near miss is HER risk: the effects fall on `b` (the one nearly caught), while `a` forms the suspicion.

## Source
- legacy: RPThemeSemanticEventMappings#05e1316fb5014845b659453e12ca8be0,7C0280261BF9D49CA7975228268164CD,911FCAEACA0847D9C0F9526C56879CAA,9637BD77E56DE649C252BDFDAB09C467 (near-discovery)
- legacy: RPThemeSemanticEventMappings#21b82b776b124e4e9e71e86cc0a341c0,8EF12AC683FEDB4130DE494E15003D39 (near-discovery)
- legacy: RPThemeSemanticEventMappings#3BB54DFF1D5D4EA12237DA231C1F58D6 (near-discovery)
- legacy: RPThemeSemanticEventMappings#4ea80979f9264761b607afe2928882b8 (near-discovery)
- legacy: RPThemeSemanticEventMappings#89F732796DF690884A73CC97891062D0 (near-discovery)
- legacy: RPThemeSemanticEventMappings#FC5ACA794A10498BC8E1F049223229BF (near-discovery)
- legacy: RPThemeSemanticEventMappings#ex-sem-8 (near-discovery)
- legacy: RPThemeSemanticStatMappings#1706CDBC915F27889841DC31CEDE58B5 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#1FC39EB3AADCE250F708DEE4B36687CE (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#1af6861e7ea04cf8bdf37c7a3dc48d77 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#32DFAB0B181916B2B8A4770878668698 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#3f7b9a4aeab2410fbbbc265d2b2e314b (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#46103694B91184699B9603B5DF8E5D5C (Desire increase)
- legacy: RPThemeSemanticStatMappings#4CD905CD6E128B6A12E0CC614CC615B4 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#4FE19CDD1EFECCA881FBDC16C090C9D5 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#59C069CB384A2805ED808F8997DB91C3 (Desire increase)
- legacy: RPThemeSemanticStatMappings#5af4cadd64f04199bdbc86b0903f192f (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#6DE3B4627275A03510E71FB5BD81799D (Desire increase)
- legacy: RPThemeSemanticStatMappings#B156E6A873ECE719D77A6F4285823CFE (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#C08E43C6729C74822EAF83717854E1BA (Desire increase)
- legacy: RPThemeSemanticStatMappings#DB65E5D58880833615654B995F62B705 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#FED90EF25DA29349D4262BCD698D4669 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#a746b21c1ea0448d82dc613fc7b23016 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#c83d1355ce3b4f82aff548ede79c83de (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":false},{"name":"what","type":"Text","required":true}],"effects":["add(agent(b).disposition.selfRegard, -2)","add(agent(b).disposition.conscience, -1)","add(agent(b).sex.libido, 1)","add(agent(b).affect.thrill, 2)"],"influence":[{"perceiver":"a","effects":["believe(perceiver, fact(\u0027suspected\u0027, {a: a, b: b}), value: true, confidence: 0.55, level: 1, pretence: \u0027\u0027)"]}],"milestoneCandidate":false,"extractionHint":"The affair or a betrayal is nearly exposed: someone almost sees, hears, or walks in on it and the moment passes. Not an actual discovery, and not a risk that exists only in someone\u0027s mind. a is the person who nearly found out, b the one nearly caught. `what` names what he almost saw in the act\u0027s own words. Fill `how` with the evidence: `saw` (he glimpsed them), `heard` (a sound through a wall or a door), `told` (someone said something), or `found-evidence` (a mark, a receipt, a photograph)."}
```
