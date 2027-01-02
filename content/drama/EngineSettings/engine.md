---
kind: EngineSettings
entryId: engine
scope: Global
title: Engine settings
---

## Description
Engine-wide settings: snapshot every committed step, prompt retention 20 steps, top-5 suggestions, tendency influence cap 0.5, genesis click spread 20, one genesis repair, the prompt section budgets, the A-35 channel tags (public/covert/private), the per-role model seeds, auto-play capped at 12 steps, session defaults with the seeded genesis mode Review, the D-161 open-commitment policy, the Slice 2 encounter exposureRisk block (encounter-only; display never reads it), the D-437 speech progression block, and the D-527 behavioral policies (advanceResponse, finish, postEncounter, director, claimModes, displayRisk, placement, privateTarget).

## Source
- generated: CONTENT-S2.md (EngineSettings engine)

## Payload
```json
{
    "encounter": { "maxActBudget": 8 },
    "routes": {
        "privateRoomMinAdmittedBand": 1,
        "willingSlipMinAdmittedBand": 1,
        "minPartyBeatsBeforeWillingRoute": 7,
        "coverRouteAlignment": 0.78,
        "talkSlipRouteAlignment": 0.72,
        "willingSlipRouteAlignment": 0.84,
        "privateRoomRouteAlignment": 0.88,
        "nonFinishEndEnabled": true
    },
    "snapshotEveryK":  1,
    "promptRetentionSteps":  20,
    "suggestionsTopK":  5,
    "tendencyInfluenceCap":  0.5,
    "genesisClickSpread":  20,
    "maxRepairsGenesis":  1,
    "sectionBudgets":  {
                           "system":  8000,
                           "self":  15000,
                           "location":  2000,
                           "history":  24000,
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
                                              "nearbyPeopleCap":  3,
                                           "maxCoverDiscoverRisk": 60
                                          }
                     },
    "speech":  {
                   "arousalLow":  30,
                   "arousalHigh":  70,
                   "midClimb":  1,
                   "highClimb":  2,
                   "hesitantPull":  -1,
                   "finishClimb":  2,
                   "adorationArousalFloor":  45,
                   "facadeConversationCeiling":  1,
                   "facadeWhisperCeiling":  2,
                   "facadeWhisperAmount":  2,
                   "facadeNonSpokenIntensity":  2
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
                            "deferralMinutes":  60,
                            "nonActBand":  1
                        },
    "finish":  {
                   "intenseWifeHeatThreshold":  0.65,
                   "refractoryBase":  9,
                   "refractoryRecoverySlope":  0.07,
                   "refractoryMinBeats":  2,
                   "refractoryMaxBeats":  8
               },
    "postEncounter":  {
                          "maxBeats":  10,
                          "worldBeatsBeforeRealization":  2
                      },
    "director":  {
                     "husbandAlignedUtility":  0.80,
                     "husbandUnalignedUtility":  0.20,
                     "husbandWatchingScale":  0.30,
                     "husbandFacilitateOpenScale":  0.25,
                     "husbandFacilitateCovertScale":  0.30,
                     "husbandParticipatingScale":  0.25,
                     "husbandCoupleScale":  0.20,
                     "husbandConfrontScale":  0.20,
                     "husbandMaxUtility":  1.0,
                     "displayBaseUtility":  0.70,
                     "displayExhibitionismScale":  0.30,
                     "displayMinUtility":  0.70,
                     "displayMaxUtility":  1.0,
                     "urgencyMin":  0.0,
                     "urgencyMax":  1.0,
                     "maxOpenActContinuationBeats":  0,
                     "recentActFamilyWindow":  8,
                     "recentActFamilyPenalty":  0.75,
                     "recentActFamilyPenaltyFloor":  0.40,
                     "actBandFitSpread":  0.03,
                     "actBandFitFloor":  0.79,
                     "recentRouteOpenerDamping":  0.50,
                     "hesitantMaxWifeArousal":  70
                 },
    "claimModes":  {
                       "attachmentCeiling":  100,
                       "facadeThemeBonus":  40,
                       "stagThemeBonus":  40,
                       "husbandJoinsBonus":  70,
                       "husbandWatchesBonus":  20,
                       "permittedArrangementWeight":  40,
                       "permittedNoArrangementWeight":  1
                   },
    "displayRisk":  {
                        "knownAttentiveFloor":  40,
                        "attentiveNearRisk":  1.0,
                        "obliviousNearRisk":  0.5,
                        "believedNearThrillBonus":  1.0
                    },
    "placement":  {
                      "quietHouseMultiplier":  0.8,
                      "normalHouseMultiplier":  1.0
                  },
    "privateTarget":  {
                          "minWords":  20,
                          "maxWords":  80,
                          "maxSentences":  2
                      },
    "awareness":  {
                      "attentivenessPerNoticed":  5,
                      "perceptivenessPerNoticed":  2,
                      "attentivenessPerNearDiscovery":  3,
                      "perceptivenessPerNearDiscovery":  1,
                      "maxAttentivenessGainPerStep":  10,
                      "maxPerceptivenessGainPerStep":  4
                  },
    "husbandWitness":  {
                           "perceptivenessWeight":  0.5,
                           "attentivenessWeight":  0.5,
                           "attentiveFloor":  40
                       },
    "husbandResponse":  {
                            "confrontJealousy":  60,
                            "confrontTension":  55,
                            "confrontDiscretion":  50,
                            "giveSpaceCompersionFloor":  55,
                            "giveSpaceVoyeurismCeiling":  45,
                            "joinCompersion":  60,
                            "joinAssertiveness":  60,
                            "watchVoyeurism":  60,
                            "watchRiskTolerance":  40
                        },
    "husbandInterrupt":  {
                             "baseChance":  0.05,
                             "walkInChance":  0.1,
                             "trafficChance":  0.05,
                             "encounterRiskChance":  0.1,
                             "obliviousPerceptivenessCeiling":  30
                         }
}
```
