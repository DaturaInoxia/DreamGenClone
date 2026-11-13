---
kind: FactType
entryId: resistance-breaks
scope: Global
title: resistance-breaks
---

## Description
The wife stops refusing an act or an advance she was resisting and allows it, in the scene. Not a first hesitation, and not a limit she states and keeps.

## Source
- legacy: RPThemeSemanticEventMappings#411D86F677D8293DE50BBEE3F5CFD89E (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#66C49168FBCEA018F04C72D399B0F968 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#6B25DB110773F7A4D9D26A3A33784AB3 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#9133DD476FC0B83BEAF38AB97E28652F (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#9870c246ac014c66b8941b4d45aa6188 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#D394173F02C07795C4EEBDB01910B836 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#D81570D3B4E20BF527BFA0CFA46F0619 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#F95F0193ED63C284C4D51771777FB975 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#ccfd8704e1c44d3cb35612ab1e7300a9 (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#d673ca912510470f88c21f713b9bd9ed (resistance-breaks)
- legacy: RPThemeSemanticEventMappings#ex-sem-7 (resistance-breaks)
- legacy: RPThemeSemanticStatMappings#00D0B42F6ADDEAE4C98148FA43630937 (Desire increase)
- legacy: RPThemeSemanticStatMappings#147671d617ba4755b3286329a291abaf (Desire increase)
- legacy: RPThemeSemanticStatMappings#1763b6574fcc4f44997bed1866bfbec5 (Desire increase)
- legacy: RPThemeSemanticStatMappings#2204ADC7AB19A0F7F32A869469C7BACF (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#59e8dae5bf4c4cf8b3f67b3d0927a9db (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#5C7B3B936BA41BF6960773B93EEF8DFD (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#725B1FA89C5668841AFA7D286EF343A4 (Desire increase)
- legacy: RPThemeSemanticStatMappings#83B0FE8B9C1D4ECAE74FABEB7F23B545 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#8F40D6DC6DC2710FF1D5F096944857D2 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#A479B6B0FE901A70D1E4D21C410D750F (Desire increase)
- legacy: RPThemeSemanticStatMappings#CA4210BC786EE5CDB01C95EBF35576D0 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#D1832E0A26D6BAABA70F3D676EA53B0E (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#DFF8A0D20D6D1D6E4DA27E67E4C27EB6 (Desire increase)
- legacy: RPThemeSemanticStatMappings#E149D0FACEDFBD8704327031B8506D77 (Desire increase)
- legacy: RPThemeSemanticStatMappings#c43c505b979f49da98711e7802760082 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#d72eb765944d422b83e83d3bd2997b04 (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 1)","add(agent(a).disposition.impulseControl, -1)","add(agent(a).disposition.conscience, -1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The wife stops refusing an act or an advance she was resisting and allows it, in the scene. Not a first hesitation, and not a limit she states and keeps."}
```
