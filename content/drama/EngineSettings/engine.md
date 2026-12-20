---
kind: EngineSettings
entryId: engine
scope: Global
title: Engine settings
---

## Description
Engine-wide settings: snapshot every committed step, prompt retention 20 steps, top-5 suggestions, tendency influence cap 0.5, genesis click spread 20, one genesis repair, the prompt section budgets, the A-35 channel tags (public/covert/private), the per-role model seeds, auto-play capped at 12 steps, session defaults with the seeded genesis mode Review, the D-161 open-commitment policy, the Slice 2 encounter exposureRisk block (encounter-only; display never reads it), and the D-437 speech progression block.

## Source
- generated: CONTENT-S2.md (EngineSettings engine)

## Payload
```json
{"snapshotEveryK":1,"promptRetentionSteps":20,"suggestionsTopK":5,"tendencyInfluenceCap":0.5,"genesisClickSpread":20,"maxRepairsGenesis":1,"sectionBudgets":{"system":8000,"self":11000,"location":2000,"history":12000,"beliefs":4000,"contract":7000,"style":4000,"format":1500,"anchor":800,"frame":1600,"speech":2000},"channelFormat":{"publicTag":"public","covertTag":"covert","privateTag":"private"},"modelSeeds":[{"role":"DramaRender","temperature":0.9,"topP":0.95,"maxTokens":4000,"thinking":"None"},{"role":"DramaNarrativeClose","temperature":0.8,"topP":0.9,"maxTokens":600,"thinking":"None"},{"role":"DramaVerifier","temperature":0.2,"topP":0.9,"maxTokens":1200,"thinking":"None"},{"role":"DramaExtraction","temperature":0.2,"topP":0.9,"maxTokens":2000,"thinking":"None"},{"role":"DramaGenesis","temperature":0.8,"topP":0.95,"maxTokens":3000,"thinking":"None"},{"role":"DramaContentConversion","temperature":0.7,"topP":0.95,"maxTokens":4000,"thinking":"None"}],"autoPlay":{"maxSteps":60},"sessionDefaults":{"tendencyInfluence":0.5,"crossingPropensityScale":1.0,"intensityFloor":1,"intensityCeiling":5,"genesisMode":"Review"},"closeExtraction":true,"commitments":{"horizonMinutes":{"later-tonight":240,"soon":90,"tomorrow":720},"graceMinutes":30,"importanceOrder":["critical","major","minor"],"maxSurfaced":2},"exposureRisk":{"wifeWillingness":{"weights":{"affect.arousal":20,"affect.thrill":15,"disposition.boundaryFirmness":-10,"disposition.exhibitionism":25,"disposition.receptivity":10,"sex.libido":20},"tierThresholds":{"freed":20,"bare":45,"undressed":70}},"stateBonus":{"maxTiers":1,"threshold":65,"weights":{"affect.arousal":40,"affect.thrill":35,"need.climax":25}},"husbandCaution":{"watchfulFloor":40,"nearWatchfulCap":2,"nearObliviousCap":3,"believedFarCap":3,"unknownCap":2},"otherMan":{"weights":{"disposition.assertiveness":15,"disposition.discretion":-15,"drive.pursuit":15},"maxTierDelta":1},"hardCeilings":{"visibleBystanderCap":0,"walkInUnlockedCap":0,"highTrafficCap":3,"nearbyPeopleCap":3}},"speech":{"arousalLow":30,"arousalHigh":70,"midClimb":1,"highClimb":2,"hesitantPull":-1,"finishClimb":2,"husbandArousalFloor":45}}
```
