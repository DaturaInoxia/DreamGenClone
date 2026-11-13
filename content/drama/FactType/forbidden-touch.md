---
kind: FactType
entryId: forbidden-touch
scope: Global
title: forbidden-touch
---

## Description
Physical contact the situation forbids and that carries sexual intent (a is the character for whom it is forbidden, b the person they touch): a touch between the wife and the other man that both know crosses the line, or a spouse's touch that betrays the affair or crosses a boundary one of them has stated. Not ordinary affection, grooming, a greeting, helping someone with their clothing, or a long-married couple's casual touch — straightening a husband's collar, however deliberate, is not this fact.

## Source
- legacy: RPThemeSemanticEventMappings#0D6ECAE32C9A7EF22E0204FF9B2558C5 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#21ef4756f33d4ac795d898afda13fbb3 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#2410AE869EF5945089E6BEB70A84D18C (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#26C8ED55A125077C752EAA65485686A8 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#5408cfb66976481682878a1a2cbfd4bb (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#7F5EDB44B10781031CCBC2FFA0C121E7 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#854762ADB6F178D21AF11D7D9862F933 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#B1DF9AE12BDF66957E36ED2410155848 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#EDFEFA1DD26C97F24B38F38489C09D6D (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#bd25ea13752143eaaa3ae18537d938ca (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#ex-sem-5 (forbidden-touch)
- legacy: RPThemeSemanticEventMappings#exv2-sem-4 (forbidden-touch)
- legacy: RPThemeSemanticStatMappings#087DC5117FBAD28F906FDE3B3945593C (Desire increase)
- legacy: RPThemeSemanticStatMappings#338483edae0d4d43bfe2e52ec49da63f (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#495EE55E514FD0E314D2DDE1C1A6769F (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#49E42CD2BAAD11B8D8CA4E1DFEBEB2F7 (Desire increase)
- legacy: RPThemeSemanticStatMappings#58DCA50CA05AD0D282E4DA0D86E61123 (Desire increase)
- legacy: RPThemeSemanticStatMappings#613E4882A7D0E5EEE8A1BCC0A2D43EF9 (Desire increase)
- legacy: RPThemeSemanticStatMappings#6F77CC3E0592857206CE35B51D9BDD81 (Desire increase)
- legacy: RPThemeSemanticStatMappings#769dd855bb81404f94d4ec8a31909c46 (Desire increase)
- legacy: RPThemeSemanticStatMappings#93BC7160ABC521215D8F63474AB8940D (Desire increase)
- legacy: RPThemeSemanticStatMappings#9c1140747b714763ad68c40d332f1b91 (Desire increase)
- legacy: RPThemeSemanticStatMappings#E27C8CB69439302208C8D3CEAC111942 (Desire increase)
- legacy: RPThemeSemanticStatMappings#bd44bece17494f70bb63a2a544431e37 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-8 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-9 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#exv2-stm-7 (Desire increase)
- legacy: RPThemeSemanticStatMappings#exv2-stm-8 (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 1)","add(agent(a).disposition.conscience, -3)","add(agent(a).disposition.impulseControl, -1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Physical contact the situation forbids and that carries sexual intent (a is the character for whom it is forbidden, b the person they touch): a touch between the wife and the other man that both know crosses the line, or a spouse\u0027s touch that betrays the affair or crosses a boundary one of them has stated. Not ordinary affection, grooming, a greeting, helping someone with their clothing, or a long-married couple\u0027s casual touch \u2014 straightening a husband\u0027s collar, however deliberate, is not this fact."}
```
