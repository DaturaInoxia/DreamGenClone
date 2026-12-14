---
kind: EngineSettings
entryId: engine
scope: Global
title: Engine settings
---

## Description
Engine-wide settings: snapshot every committed step, prompt retention 20 steps, top-5 suggestions, tendency influence cap 0.5, genesis click spread 20, one genesis repair, the prompt section budgets, the A-35 channel tags (public/covert/private), the per-role model seeds, auto-play capped at 12 steps, and session defaults with the seeded genesis mode Review, plus the D-161 open-commitment policy: horizon band offsets (soon 90m, later-tonight 240m, tomorrow 720m), a 30-minute grace before a promise lapses, the importance order critical > major > minor, and at most two commitments surfaced in one beat.

## Source
- generated: CONTENT-S2.md (EngineSettings engine)

## Payload
```json
{
  "snapshotEveryK": 1,
  "promptRetentionSteps": 20,
  "suggestionsTopK": 5,
  "tendencyInfluenceCap": 0.5,
  "genesisClickSpread": 20,
  "maxRepairsGenesis": 1,
  "sectionBudgets": {
    "system": 8000,
    "self": 20000,
    "location": 2000,
    "history": 12000,
    "beliefs": 4000,
    "contract": 7000,
    "style": 4000,
    "format": 1500,
    "anchor": 800,
    "frame": 1600
  },
  "channelFormat": {
    "publicTag": "public",
    "covertTag": "covert",
    "privateTag": "private"
  },
  "modelSeeds": [
    {
      "role": "DramaRender",
      "temperature": 0.9,
      "topP": 0.95,
      "maxTokens": 4000,
      "thinking": "None"
    },
    {
      "role": "DramaNarrativeClose",
      "temperature": 0.8,
      "topP": 0.9,
      "maxTokens": 600,
      "thinking": "None"
    },
    {
      "role": "DramaVerifier",
      "temperature": 0.2,
      "topP": 0.9,
      "maxTokens": 1200,
      "thinking": "None"
    },
    {
      "role": "DramaExtraction",
      "temperature": 0.2,
      "topP": 0.9,
      "maxTokens": 2000,
      "thinking": "None"
    },
    {
      "role": "DramaGenesis",
      "temperature": 0.8,
      "topP": 0.95,
      "maxTokens": 3000,
      "thinking": "None"
    },
    {
      "role": "DramaContentConversion",
      "temperature": 0.7,
      "topP": 0.95,
      "maxTokens": 4000,
      "thinking": "None"
    }
  ],
  "autoPlay": {
    "maxSteps": 60
  },
  "sessionDefaults": {
    "tendencyInfluence": 0.5,
    "crossingPropensityScale": 1.0,
    "intensityFloor": 1,
    "intensityCeiling": 5,
    "genesisMode": "Review"
  },
  "closeExtraction": true,
  "commitments": {
    "horizonMinutes": {
      "soon": 90,
      "later-tonight": 240,
      "tomorrow": 720
    },
    "graceMinutes": 30,
    "importanceOrder": [
      "critical",
      "major",
      "minor"
    ],
    "maxSurfaced": 2
  }
}
```
