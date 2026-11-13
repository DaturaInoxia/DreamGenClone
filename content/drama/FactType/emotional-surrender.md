---
kind: FactType
entryId: emotional-surrender
scope: Global
title: emotional-surrender
---

## Description
A character stops resisting an attraction or the affair and lets it carry them: admits the feeling and acts on it in the scene. Not a moment of weakness they pull back from.

## Source
- legacy: RPThemeSemanticEventMappings#4f43aadaba89444cb2d602b7cb235848 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#57B442F541796B44B1C7000F653EB7EC (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#5C3EEFE7D5E100F33964EF8BAE4EC218 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#8796C797405037C3DEF42D252846F57C (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#8c2484bc85ce4a5099769c5944f61b1f (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#A485E8EF2C8D295B805E1A53E388863F (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#A860228A29AF5589E68759558D18C1C1 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#ADEFB2A74A6A25DD4CC2BC06029F51B6 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#F0F27083C7475597F4B341312CAFC907 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#ece7b300629e494f888cadb962b45b38 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#ex-sem-2 (emotional-surrender)
- legacy: RPThemeSemanticEventMappings#exv2-sem-2 (emotional-surrender)
- legacy: RPThemeSemanticStatMappings#056F40095D644D2BEA2B0917752D5357 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#0C61C53AF5A4E78384734B9B644BF41E (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#0f5862705f174635b02cda53ec65f075 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#38ABFFDAB13618CAC1442145D13109E3 (Desire increase)
- legacy: RPThemeSemanticStatMappings#3AE014F92FCBEF4E8C2ED529FFB456DC (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#3FEF65C22F9767670546C46CA34797F6 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#4463E501F01AEF69CA527F84124320F5 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#48113F0EF56E596939A183068F9D0E06 (Desire increase)
- legacy: RPThemeSemanticStatMappings#48324C44EFCF321EB37D3962CA25E4F3 (Desire increase)
- legacy: RPThemeSemanticStatMappings#5BE4C535346D1BBEF8F5F8419E0414C4 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#688e5bc724bd462b82269ad652e9ab13 (Desire increase)
- legacy: RPThemeSemanticStatMappings#7AF3C90995012C308AD6D422906A0B4F (Desire increase)
- legacy: RPThemeSemanticStatMappings#80E95E92210E25785AAFF920060CAFA2 (Desire increase)
- legacy: RPThemeSemanticStatMappings#86D3890EC4A93A787A7F41EEF0362752 (Desire increase)
- legacy: RPThemeSemanticStatMappings#8DD834E4169FC79049C010CF757D2EC2 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#A07CADAFD13B68BECB39E18F358F0883 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#B54AABF1CE6ADDF5A2C9280C0FA213AE (Desire increase)
- legacy: RPThemeSemanticStatMappings#CB74BE9FF825B6F29898894E43F736EF (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#D7A4643673F61223D7C4C6920ABCC51F (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#F67FB51CE661BC5BC818D2197F5088AF (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#a1ea64748daf4b80a48453ac04546000 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#a8b748d961774422a0813ca367de052e (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#bcbe6a33be7f4a8e808a4ca637ca2544 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ecb16b29f96c4aedbf75172d29dfc0a6 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-3 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-4 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#exv2-stm-3 (Desire increase)
- legacy: RPThemeSemanticStatMappings#exv2-stm-4 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#fbaf7787f4c440a98bb329aabce9c3d9 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -1)","add(agent(a).disposition.impulseControl, -1)","add(agent(a).sex.libido, 1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character stops resisting an attraction or the affair and lets it carry them: admits the feeling and acts on it in the scene. Not a moment of weakness they pull back from."}
```
