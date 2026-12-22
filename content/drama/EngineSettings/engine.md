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
{
    "encounter": { "maxActBudget": 8 },
    "snapshotEveryK":  1,
    "promptRetentionSteps":  20,
    "suggestionsTopK":  5,
    "tendencyInfluenceCap":  0.5,
    "genesisClickSpread":  20,
    "maxRepairsGenesis":  1,
    "sectionBudgets":  {
                           "system":  8000,
                           "self":  11000,
                           "location":  2000,
                           "history":  12000,
                           "beliefs":  4000,
                           "contract":  7000,
                           "style":  4000,
                           "format":  1500,
                           "anchor":  800,
                           "frame":  1600,
                           "speech":  4000
                       },
    "channelFormat":  {
                          "publicTag":  "public",
                          "covertTag":  "covert",
                          "privateTag":  "private"
                      },
    "modelSeeds":  [
                       {
                           "role":  "DramaRender",
                           "temperature":  0.9,
                           "topP":  0.95,
                           "maxTokens":  4000,
                           "thinking":  "None"
                       },
                       {
                           "role":  "DramaNarrativeClose",
                           "temperature":  0.8,
                           "topP":  0.9,
                           "maxTokens":  600,
                           "thinking":  "None"
                       },
                       {
                           "role":  "DramaVerifier",
                           "temperature":  0.2,
                           "topP":  0.9,
                           "maxTokens":  1200,
                           "thinking":  "None"
                       },
                       {
                           "role":  "DramaExtraction",
                           "temperature":  0.2,
                           "topP":  0.9,
                           "maxTokens":  2000,
                           "thinking":  "None"
                       },
                       {
                           "role":  "DramaGenesis",
                           "temperature":  0.8,
                           "topP":  0.95,
                           "maxTokens":  3000,
                           "thinking":  "None"
                       },
                       {
                           "role":  "DramaContentConversion",
                           "temperature":  0.7,
                           "topP":  0.95,
                           "maxTokens":  4000,
                           "thinking":  "None"
                       }
                   ],
    "autoPlay":  {
                     "maxSteps":  60
                 },
    "sessionDefaults":  {
                            "tendencyInfluence":  0.5,
                            "crossingPropensityScale":  1.0,
                            "intensityFloor":  1,
                            "intensityCeiling":  5,
                            "genesisMode":  "Review"
                        },
    "closeExtraction":  true,
    "commitments":  {
                        "horizonMinutes":  {
                                               "later-tonight":  240,
                                               "soon":  90,
                                               "tomorrow":  720
                                           },
                        "graceMinutes":  30,
                        "importanceOrder":  [
                                                "critical",
                                                "major",
                                                "minor"
                                            ],
                        "maxSurfaced":  2
                    },
    "exposureRisk":  {
                         "wifeWillingness":  {
                                                 "weights":  {
                                                                 "affect.arousal":  20,
                                                                 "affect.thrill":  15,
                                                                 "disposition.boundaryFirmness":  -10,
                                                                 "disposition.exhibitionism":  25,
                                                                 "disposition.receptivity":  10,
                                                                 "sex.libido":  20
                                                             },
                                                 "tierThresholds":  {
                                                                        "freed":  20,
                                                                        "bare":  45,
                                                                        "undressed":  70
                                                                    }
                                             },
                         "stateBonus":  {
                                            "maxTiers":  1,
                                            "threshold":  65,
                                            "weights":  {
                                                            "affect.arousal":  40,
                                                            "affect.thrill":  35,
                                                            "need.climax":  25
                                                        }
                                        },
                         "husbandCaution":  {
                                                "watchfulFloor":  40,
                                                "nearWatchfulCap":  2,
                                                "nearObliviousCap":  3,
                                                "believedFarCap":  3,
                                                "unknownCap":  2
                                            },
                         "otherMan":  {
                                          "weights":  {
                                                          "disposition.assertiveness":  15,
                                                          "disposition.discretion":  -15,
                                                          "drive.pursuit":  15
                                                      },
                                          "maxTierDelta":  1
                                      },
                         "hardCeilings":  {
                                              "visibleBystanderCap":  0,
                                              "walkInUnlockedCap":  0,
                                              "highTrafficCap":  3,
                                              "nearbyPeopleCap":  3
                                          }
                     },
    "speech":  {
                   "arousalLow":  30,
                   "arousalHigh":  70,
                   "midClimb":  1,
                   "highClimb":  2,
                   "hesitantPull":  -1,
                   "finishClimb":  2,
                   "adorationArousalFloor":  45
               },
    "advanceResponse":  {
                            "bands":  [
                                          {
                                              "band":  1,
                                              "acceptFloor":  0.55,
                                              "compromiseFloor":  0.35,
                                              "deferFloor":  0.20
                                          },
                                          {
                                              "band":  2,
                                              "acceptFloor":  0.65,
                                              "compromiseFloor":  0.45,
                                              "deferFloor":  0.30
                                          },
                                          {
                                              "band":  3,
                                              "acceptFloor":  0.75,
                                              "compromiseFloor":  0.55,
                                              "deferFloor":  0.40
                                          },
                                          {
                                              "band":  4,
                                              "acceptFloor":  0.85,
                                              "compromiseFloor":  0.65,
                                              "deferFloor":  0.50
                                          },
                                          {
                                              "band":  5,
                                              "acceptFloor":  0.95,
                                              "compromiseFloor":  0.75,
                                              "deferFloor":  0.60
                                          },
                                          {
                                              "band":  6,
                                              "acceptFloor":  1.05,
                                              "compromiseFloor":  0.85,
                                              "deferFloor":  0.70
                                          },
                                          {
                                              "band":  7,
                                              "acceptFloor":  1.15,
                                              "compromiseFloor":  0.95,
                                              "deferFloor":  0.80
                                          },
                                          {
                                              "band":  8,
                                              "acceptFloor":  1.25,
                                              "compromiseFloor":  1.05,
                                              "deferFloor":  0.90
                                          }
                                      ],
                            "formula":  {
                                            "baseScore":  0.5,
                                            "differenceScale":  1.15,
                                            "libidoWeight":  0.45,
                                            "arousalWeight":  0.35,
                                            "attractionWeight":  0.2,
                                            "conscienceWeight":  0.4,
                                            "boundaryWeight":  0.25,
                                            "privacyWeight":  0.2,
                                            "guiltWeight":  0.15,
                                            "wifeReceptivityWeight":  0.15,
                                            "wifeAttentionWeight":  0.1,
                                            "wifeMarriageDissatisfactionWeight":  0.2,
                                            "otherPursuitWeight":  0.2,
                                            "otherTrustWeight":  0.15,
                                            "otherStakesWeight":  0.1,
                                            "otherAttentionWeight":  0.05
                                        },
                            "deferralMinutes":  60
                        },
    "finish":  {
                   "intenseWifeHeatThreshold":  0.65
               }
}
```
