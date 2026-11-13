---
kind: FactType
entryId: seduction-push
scope: Global
title: seduction-push
---

## Description
The other man makes a deliberate move to escalate: a sexual suggestion, a touch that asks for more, an invitation he expects answered. Not charm, banter, or ordinary attentiveness.

## Source
- legacy: RPThemeSemanticEventMappings#07bbc4cfd96b47b39e40ccec83735edf (seduction-push)
- legacy: RPThemeSemanticEventMappings#195FAE1A3AB7F374F27D753759A10724 (seduction-push)
- legacy: RPThemeSemanticEventMappings#249aa28d0d3d43309572da85ae073b22 (seduction-push)
- legacy: RPThemeSemanticEventMappings#24B781CD6375EB80CE2F032ECAF903FA (seduction-push)
- legacy: RPThemeSemanticEventMappings#33F16D9B62821A89C8E461099D614A96 (seduction-push)
- legacy: RPThemeSemanticEventMappings#4427075712C2F424535FF8A00DFCCF4E (seduction-push)
- legacy: RPThemeSemanticEventMappings#47E7A8BEE6A4993913AC32CCBCEF099F (seduction-push)
- legacy: RPThemeSemanticEventMappings#69ddf40fd6704ef48e5ed9205269fe38 (seduction-push)
- legacy: RPThemeSemanticEventMappings#A02552AC6180B3ECFCC8177D8D2220E2 (seduction-push)
- legacy: RPThemeSemanticEventMappings#A503272F173BBAEC96CAE6D8769B4F4E (seduction-push)
- legacy: RPThemeSemanticEventMappings#ex-sem-4 (seduction-push)
- legacy: RPThemeSemanticStatMappings#50de0fcc81dc493cbf792d3fc7aeb236 (Desire increase)
- legacy: RPThemeSemanticStatMappings#52512b89bbe54f6f8ef1e8131ae1ddb6 (Dominance decrease)
- legacy: RPThemeSemanticStatMappings#6C71047F66BFB8594BC16CDF193EAA7C (Desire increase)
- legacy: RPThemeSemanticStatMappings#6CD4C7F4AC7D2BD401BA04C7CA7C28E8 (Desire increase)
- legacy: RPThemeSemanticStatMappings#6D558A05632C400F15D6DBE575D4E672 (Desire increase)
- legacy: RPThemeSemanticStatMappings#AB61D26CF5B8D0285104F7DEF9BEF1C8 (Tension increase)
- legacy: RPThemeSemanticStatMappings#AEE08C9ADDF7131B8B92D6E05E8ECCA4 (Desire increase)
- legacy: RPThemeSemanticStatMappings#C3498FDE936900CBFDAFCFAA47054B5F (Desire increase)
- legacy: RPThemeSemanticStatMappings#E82E1AB211E71730939BBE4559580CA1 (Dominance decrease)
- legacy: RPThemeSemanticStatMappings#EC6AB0F03C4B74BAF9FBD610B581E668 (Desire increase)
- legacy: RPThemeSemanticStatMappings#F325168B05143B7E7AF981958EB98F3E (Desire increase)
- legacy: RPThemeSemanticStatMappings#bfe9eed16b194a309a0bfe7268d47739 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-6 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-7 (Tension increase)
- legacy: RPThemeSemanticStatMappings#fd4b021aec3b487ba8ea3b615e4c4fb6 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 1)","add(agent(a).disposition.assertiveness, -1)","add(agent(a).affect.tension, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The other man makes a deliberate move to escalate: a sexual suggestion, a touch that asks for more, an invitation he expects answered. Not charm, banter, or ordinary attentiveness."}
```
