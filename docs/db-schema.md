# DreamGenClone database schema — generated reference

<!-- GENERATED FILE — do not edit by hand. Regenerate: helpers/dbq.ps1 schema-export. Verify: helpers/dbq.ps1 schema-verify. -->

**The schema is already known — do not introspect it with a throwaway Python/sqlite3 script.**
This is the complete schema of the working SQLite database (`DreamGenClone.Web/data/dreamgenclone.dev.db`):
every table, column, type, primary key, default, foreign key, explicit index and the authoritative
`CREATE TABLE` DDL.

- Tables: **191** · Views: **0** · Triggers: **0** · Explicit indexes: **170**
- List tables: `helpers/dbq.ps1 tables`
- One table: `helpers/dbq.ps1 schema <TableName>`
- Run SQL: `helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/<file>.sql [id]` (or a new `.sql` file under `DreamGenClone.DbQuery/queries/`)
- Schema drift check: `helpers/dbq.ps1 schema-verify` (run after any migration; regenerate with `schema-export`)
- The live run/harness copy: set `DREAMGEN_DB=<path>` before any of the commands

## Table index

| Table | Columns |
|---|---|
| [`ActorVantages`](#actorvantages) | 6 |
| [`AppMetadata`](#appmetadata) | 3 |
| [`ApprovedMediaDerivatives`](#approvedmediaderivatives) | 11 |
| [`ApprovedSceneFrameDecisions`](#approvedsceneframedecisions) | 18 |
| [`BackgroundCharacterProfiles`](#backgroundcharacterprofiles) | 5 |
| [`BaseStatProfiles`](#basestatprofiles) | 8 |
| [`CharacterBodyCards`](#characterbodycards) | 14 |
| [`CharacterIdentityAngleAttempts`](#characteridentityangleattempts) | 17 |
| [`CharacterIdentityAngles`](#characteridentityangles) | 15 |
| [`CharacterIdentityBodyViews`](#characteridentitybodyviews) | 27 |
| [`CharacterIdentityBuildSteps`](#characteridentitybuildsteps) | 18 |
| [`CharacterIdentityBuilds`](#characteridentitybuilds) | 11 |
| [`CharacterIdentityLinks`](#characteridentitylinks) | 4 |
| [`CharacterIdentityStepPlans`](#characteridentitystepplans) | 5 |
| [`CharacterImageIdentityPacks`](#characterimageidentitypacks) | 11 |
| [`CharacterLoraArtifacts`](#characterloraartifacts) | 12 |
| [`CharacterLoraCurationPolicies`](#characterloracurationpolicies) | 5 |
| [`CharacterLoraDatasetMembers`](#characterloradatasetmembers) | 10 |
| [`CharacterLoraDatasets`](#characterloradatasets) | 11 |
| [`CharacterLoraTrainingAttempts`](#characterloratrainingattempts) | 10 |
| [`CharacterLoraTrainingJobs`](#characterloratrainingjobs) | 12 |
| [`CharacterLoraTrainingProfiles`](#characterloratrainingprofiles) | 14 |
| [`CharacterProfiles`](#characterprofiles) | 12 |
| [`CharacterWardrobeLinks`](#characterwardrobelinks) | 6 |
| [`ClimaxBeatEntries`](#climaxbeatentries) | 7 |
| [`CompiledMediaBriefs`](#compiledmediabriefs) | 26 |
| [`CompiledMediaRequests`](#compiledmediarequests) | 14 |
| [`DatabaseBackups`](#databasebackups) | 7 |
| [`DramaBeliefs`](#dramabeliefs) | 10 |
| [`DramaCatalogEntries`](#dramacatalogentries) | 14 |
| [`DramaContentPackState`](#dramacontentpackstate) | 5 |
| [`DramaFacts`](#dramafacts) | 12 |
| [`DramaGenesisSeeds`](#dramagenesisseeds) | 10 |
| [`DramaLlmCalls`](#dramallmcalls) | 14 |
| [`DramaSessions`](#dramasessions) | 15 |
| [`DramaStateSnapshots`](#dramastatesnapshots) | 5 |
| [`DramaSteps`](#dramasteps) | 23 |
| [`DurableBackgroundJobs`](#durablebackgroundjobs) | 16 |
| [`FunctionModelDefaults`](#functionmodeldefaults) | 16 |
| [`HealthCheckResults`](#healthcheckresults) | 8 |
| [`HusbandAwarenessProfiles`](#husbandawarenessprofiles) | 13 |
| [`IdentityStrategyBindings`](#identitystrategybindings) | 10 |
| [`ImageCompilerProfiles`](#imagecompilerprofiles) | 19 |
| [`ImageRunCells`](#imageruncells) | 34 |
| [`ImageRuns`](#imageruns) | 13 |
| [`ImageStagingProfiles`](#imagestagingprofiles) | 13 |
| [`ImageSuiteCells`](#imagesuitecells) | 16 |
| [`ImageSuites`](#imagesuites) | 8 |
| [`ImageWorkflowPromptTemplates`](#imageworkflowprompttemplates) | 8 |
| [`MediaCapabilityCells`](#mediacapabilitycells) | 13 |
| [`MediaCapabilityProfiles`](#mediacapabilityprofiles) | 14 |
| [`MediaEditCompilationAttempts`](#mediaeditcompilationattempts) | 18 |
| [`MediaEditPromptRevisions`](#mediaeditpromptrevisions) | 7 |
| [`MediaEditSessions`](#mediaeditsessions) | 11 |
| [`MediaEditStoreMigration`](#mediaeditstoremigration) | 2 |
| [`NarrativeGateProfiles`](#narrativegateprofiles) | 7 |
| [`OrderedMediaReferenceBindings`](#orderedmediareferencebindings) | 15 |
| [`ParsedStories`](#parsedstories) | 13 |
| [`PhaseRuleOfThumb`](#phaseruleofthumb) | 5 |
| [`PoseLibraries`](#poselibraries) | 5 |
| [`PosePresets`](#posepresets) | 21 |
| [`ProducedImages`](#producedimages) | 26 |
| [`ProductionAttempts`](#productionattempts) | 25 |
| [`ProductionDerivatives`](#productionderivatives) | 10 |
| [`ProductionIntentSnapshots`](#productionintentsnapshots) | 20 |
| [`ProductionReviewDecisions`](#productionreviewdecisions) | 10 |
| [`ProductionWorkloadItems`](#productionworkloaditems) | 13 |
| [`ProductionWorkloads`](#productionworkloads) | 15 |
| [`PromptTestRuns`](#prompttestruns) | 17 |
| [`Providers`](#providers) | 27 |
| [`RPFinishFacialTypes`](#rpfinishfacialtypes) | 12 |
| [`RPFinishHisControlLevels`](#rpfinishhiscontrollevels) | 10 |
| [`RPFinishLocations`](#rpfinishlocations) | 12 |
| [`RPFinishReceptivityLevels`](#rpfinishreceptivitylevels) | 12 |
| [`RPFinishTransitionActions`](#rpfinishtransitionactions) | 12 |
| [`RPFinishingMoveMatrixRows`](#rpfinishingmovematrixrows) | 16 |
| [`RPFinishingMoveMatrixRows_Archived`](#rpfinishingmovematrixrows_archived) | 16 |
| [`RPFinishingMoveMatrixRows_Archived_v2`](#rpfinishingmovematrixrows_archived_v2) | 16 |
| [`RPPositions`](#rppositions) | 9 |
| [`RPSteerPositionMatrixRows`](#rpsteerpositionmatrixrows) | 15 |
| [`RPSteerPositionMatrixRows_Archived`](#rpsteerpositionmatrixrows_archived) | 17 |
| [`RPThemeAIGuidanceNotes`](#rpthemeaiguidancenotes) | 5 |
| [`RPThemeFitRuleClauses`](#rpthemefitruleclauses) | 7 |
| [`RPThemeFitRules`](#rpthemefitrules) | 4 |
| [`RPThemeGuidancePoints`](#rpthemeguidancepoints) | 6 |
| [`RPThemeImportIssues`](#rpthemeimportissues) | 5 |
| [`RPThemeImportRuns`](#rpthemeimportruns) | 6 |
| [`RPThemeKeywords`](#rpthemekeywords) | 5 |
| [`RPThemeMachineDefinitions`](#rpthememachinedefinitions) | 9 |
| [`RPThemeMachineStates`](#rpthememachinestates) | 7 |
| [`RPThemeMachineTransitions`](#rpthememachinetransitions) | 11 |
| [`RPThemeNarrativeGateRules`](#rpthemenarrativegaterules) | 8 |
| [`RPThemePhaseGuidance`](#rpthemephaseguidance) | 5 |
| [`RPThemeProfileThemeAssignments`](#rpthemeprofilethemeassignments) | 7 |
| [`RPThemeProfiles`](#rpthemeprofiles) | 7 |
| [`RPThemeRelationships`](#rpthemerelationships) | 3 |
| [`RPThemeSemanticEventMappings`](#rpthemesemanticeventmappings) | 11 |
| [`RPThemeSemanticStatMappings`](#rpthemesemanticstatmappings) | 11 |
| [`RPThemeStatAffinities`](#rpthemestataffinities) | 5 |
| [`RPThemeStatDecayOverrides`](#rpthemestatdecayoverrides) | 5 |
| [`RPThemeSuccessorLinks`](#rpthemesuccessorlinks) | 4 |
| [`RPThemes`](#rpthemes) | 10 |
| [`ReferenceBootstrapBatches`](#referencebootstrapbatches) | 10 |
| [`ReferenceBootstrapLocationProfiles`](#referencebootstraplocationprofiles) | 6 |
| [`ReferenceBootstrapLocationReferences`](#referencebootstraplocationreferences) | 5 |
| [`ReferenceWorkflowSettings`](#referenceworkflowsettings) | 22 |
| [`RegisteredModels`](#registeredmodels) | 50 |
| [`RoleDefinitions`](#roledefinitions) | 6 |
| [`RolePlayDebugEvents`](#roleplaydebugevents) | 13 |
| [`RolePlaySemanticInteractionAnalysisState`](#roleplaysemanticinteractionanalysisstate) | 13 |
| [`RolePlayStatKeywordCategories`](#roleplaystatkeywordcategories) | 9 |
| [`RolePlayStatKeywordRules`](#roleplaystatkeywordrules) | 4 |
| [`RolePlayV2AdaptiveStates`](#roleplayv2adaptivestates) | 48 |
| [`RolePlayV2CandidateEvaluations`](#roleplayv2candidateevaluations) | 17 |
| [`RolePlayV2CompletionMetadata`](#roleplayv2completionmetadata) | 8 |
| [`RolePlayV2ConceptInjections`](#roleplayv2conceptinjections) | 4 |
| [`RolePlayV2DecisionOptions`](#roleplayv2decisionoptions) | 11 |
| [`RolePlayV2DecisionPoints`](#roleplayv2decisionpoints) | 11 |
| [`RolePlayV2EncounterSummaries`](#roleplayv2encountersummaries) | 22 |
| [`RolePlayV2FormulaVersionRefs`](#roleplayv2formulaversionrefs) | 9 |
| [`RolePlayV2PairwiseStats`](#roleplayv2pairwisestats) | 5 |
| [`RolePlayV2PhaseTransitions`](#roleplayv2phasetransitions) | 8 |
| [`RolePlayV2ScenarioHistory`](#roleplayv2scenariohistory) | 9 |
| [`RolePlayV2SemanticEvents`](#roleplayv2semanticevents) | 9 |
| [`RolePlayV2ThemeMachineDiagnostics`](#roleplayv2thememachinediagnostics) | 12 |
| [`RolePlayV2ThemeScores`](#roleplayv2themescores) | 13 |
| [`RolePlayV2ThemeTrackerMeta`](#roleplayv2themetrackermeta) | 8 |
| [`RolePlayV2Turns`](#roleplayv2turns) | 14 |
| [`RolePlayV2UnsupportedSessionErrors`](#roleplayv2unsupportedsessionerrors) | 7 |
| [`ScenarioDefinitions`](#scenariodefinitions) | 15 |
| [`ScenarioEngineSettings`](#scenarioenginesettings) | 3 |
| [`Scenarios`](#scenarios) | 4 |
| [`SceneAssetImageEditCompilationAttempts`](#sceneassetimageeditcompilationattempts) | 18 |
| [`SceneAssetImageEditPromptRevisions`](#sceneassetimageeditpromptrevisions) | 7 |
| [`SceneAssetImageEditSessions`](#sceneassetimageeditsessions) | 9 |
| [`SceneAssetImages`](#sceneassetimages) | 45 |
| [`SceneAssets`](#sceneassets) | 75 |
| [`SceneBeatAnalysisAttempts`](#scenebeatanalysisattempts) | 19 |
| [`SceneBeatCatalogueEntries`](#scenebeatcatalogueentries) | 9 |
| [`SceneBeatCatalogues`](#scenebeatcatalogues) | 18 |
| [`SceneBeatDialogueCues`](#scenebeatdialoguecues) | 5 |
| [`SceneBeatProductionAttempts`](#scenebeatproductionattempts) | 30 |
| [`SceneBeatProductionPlans`](#scenebeatproductionplans) | 31 |
| [`SceneBeatSoundCues`](#scenebeatsoundcues) | 5 |
| [`SceneImageAttemptRetentionPolicies`](#sceneimageattemptretentionpolicies) | 6 |
| [`SceneImageBeatAnalyses`](#sceneimagebeatanalyses) | 13 |
| [`SceneImageEditCompilationAttempts`](#sceneimageeditcompilationattempts) | 18 |
| [`SceneImageEditPromptRevisions`](#sceneimageeditpromptrevisions) | 7 |
| [`SceneImageEditSessions`](#sceneimageeditsessions) | 10 |
| [`SceneImageProductionGroups`](#sceneimageproductiongroups) | 22 |
| [`SceneImagePrompts`](#sceneimageprompts) | 20 |
| [`SceneImageReferenceAssets`](#sceneimagereferenceassets) | 19 |
| [`SceneImages`](#sceneimages) | 56 |
| [`SceneLoras`](#sceneloras) | 10 |
| [`SceneMomentDiscoveryAttempts`](#scenemomentdiscoveryattempts) | 19 |
| [`SceneMomentEnrichmentAttempts`](#scenemomentenrichmentattempts) | 19 |
| [`SceneMomentEnrichments`](#scenemomentenrichments) | 27 |
| [`SceneMomentLocationLinks`](#scenemomentlocationlinks) | 8 |
| [`SceneMomentSets`](#scenemomentsets) | 22 |
| [`SceneMoments`](#scenemoments) | 11 |
| [`SceneVideoCoveragePlans`](#scenevideocoverageplans) | 5 |
| [`SceneVideos`](#scenevideos) | 45 |
| [`Sessions`](#sessions) | 16 |
| [`SpatialAnchors`](#spatialanchors) | 11 |
| [`SpatialExteriorZones`](#spatialexteriorzones) | 6 |
| [`SpatialOpenings`](#spatialopenings) | 11 |
| [`SpatialPathStops`](#spatialpathstops) | 5 |
| [`SpatialPaths`](#spatialpaths) | 6 |
| [`SpatialPlans`](#spatialplans) | 8 |
| [`SpatialRooms`](#spatialrooms) | 9 |
| [`SpatialVantages`](#spatialvantages) | 17 |
| [`StatResistanceProfiles`](#statresistanceprofiles) | 8 |
| [`StatWillingnessProfiles`](#statwillingnessprofiles) | 8 |
| [`SteeringGenerationRecords`](#steeringgenerationrecords) | 21 |
| [`StoryAnalyses`](#storyanalyses) | 8 |
| [`StoryCollectionMembers`](#storycollectionmembers) | 5 |
| [`StoryCollections`](#storycollections) | 5 |
| [`StoryRankings`](#storyrankings) | 10 |
| [`StorySummaries`](#storysummaries) | 5 |
| [`StyleProfiles`](#styleprofiles) | 16 |
| [`Templates`](#templates) | 6 |
| [`ThemeCatalog`](#themecatalog) | 12 |
| [`ThemePreferences`](#themepreferences) | 8 |
| [`ThemeProfiles`](#themeprofiles) | 5 |
| [`ToneProfiles`](#toneprofiles) | 17 |
| [`UserStoryRatings`](#userstoryratings) | 6 |
| [`WardrobeLeanRules`](#wardrobeleanrules) | 8 |
| [`_RPThemeSemanticEventMappingsBackup`](#_rpthemesemanticeventmappingsbackup) | 13 |
| [`_ScenarioBackup`](#_scenariobackup) | 4 |
| [`_backup_FunctionModelDefaults_SceneImagePreprocessor`](#_backup_functionmodeldefaults_sceneimagepreprocessor) | 9 |
| [`sqlite_sequence`](#sqlite_sequence) | 2 |

## Tables

### `ActorVantages`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `CharacterId` | TEXT | 2 | yes |  |  |
| `LocationNodeId` | TEXT |  | yes |  |  |
| `VantageId` | TEXT |  | yes |  |  |
| `SetBy` | TEXT |  | yes |  |  |
| `SetUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE ActorVantages (
    SessionId TEXT NOT NULL, CharacterId TEXT NOT NULL, LocationNodeId TEXT NOT NULL,
    VantageId TEXT NOT NULL, SetBy TEXT NOT NULL, SetUtc TEXT NOT NULL,
    PRIMARY KEY (SessionId, CharacterId))
```

### `AppMetadata`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Key` | TEXT | 1 |  |  |  |
| `Value` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE AppMetadata (
    Key TEXT PRIMARY KEY,
    Value TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ApprovedMediaDerivatives`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `MediaKind` | TEXT |  | yes |  |  |
| `SourceBriefId` | TEXT |  | yes |  |  |
| `SourceBriefProfileVersion` | TEXT |  | yes |  |  |
| `SourceCueIdsJson` | TEXT |  | yes |  |  |
| `AssetId` | TEXT |  | yes |  |  |
| `AssetChecksum` | TEXT |  | yes |  |  |
| `RealizedAlignmentJson` | TEXT |  |  |  |  |
| `ApprovedUtc` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ApprovedMediaDerivatives_SourceBrief`: `SourceBriefId`, `Version`

```sql
CREATE TABLE ApprovedMediaDerivatives (
    Id TEXT PRIMARY KEY, Version INTEGER NOT NULL, MediaKind TEXT NOT NULL,
    SourceBriefId TEXT NOT NULL, SourceBriefProfileVersion TEXT NOT NULL,
    SourceCueIdsJson TEXT NOT NULL, AssetId TEXT NOT NULL, AssetChecksum TEXT NOT NULL,
    RealizedAlignmentJson TEXT NULL, ApprovedUtc TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    UNIQUE (SourceBriefId, Version)
)
```

### `ApprovedSceneFrameDecisions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ProductionGroupId` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `SceneImageId` | TEXT |  | yes |  |  |
| `Sha256` | TEXT |  | yes |  |  |
| `CatalogueId` | TEXT |  | yes |  |  |
| `BeatId` | TEXT |  | yes |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `BeatProductionPlanVersion` | INTEGER |  | yes |  |  |
| `MomentSetId` | TEXT |  | yes |  |  |
| `MomentSetVersion` | INTEGER |  | yes |  |  |
| `MomentId` | TEXT |  | yes |  |  |
| `MomentEnrichmentId` | TEXT |  | yes |  |  |
| `MomentEnrichmentRevision` | INTEGER |  | yes |  |  |
| `Decision` | TEXT |  | yes |  |  |
| `DecidedBy` | TEXT |  | yes |  |  |
| `Note` | TEXT |  |  |  |  |
| `DecisionUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `MomentEnrichmentId` → `SceneMomentEnrichments`(`Id`) (on update NO ACTION, on delete NO ACTION)
- `SceneImageId` → `SceneImages`(`Id`) (on update NO ACTION, on delete NO ACTION)
- `ProductionGroupId` → `SceneImageProductionGroups`(`Id`) (on update NO ACTION, on delete NO ACTION)

Indexes:
- `IX_ApprovedSceneFrameDecisions_Lineage`: `CatalogueId`, `BeatProductionPlanId`, `BeatProductionPlanVersion`, `MomentSetId`, `MomentSetVersion`, `MomentId`, `MomentEnrichmentId`, `MomentEnrichmentRevision`
- `IX_ApprovedSceneFrameDecisions_SceneImage`: `SceneImageId`
- `UX_ApprovedSceneFrameDecisions_CurrentApproved` (unique, partial): `ProductionGroupId`

```sql
CREATE TABLE ApprovedSceneFrameDecisions (
    Id TEXT PRIMARY KEY,
    ProductionGroupId TEXT NOT NULL,
    Version INTEGER NOT NULL CHECK (Version > 0),
    SceneImageId TEXT NOT NULL,
    Sha256 TEXT NOT NULL CHECK (length(trim(Sha256)) > 0),
    CatalogueId TEXT NOT NULL,
    BeatId TEXT NOT NULL,
    BeatProductionPlanId TEXT NOT NULL,
    BeatProductionPlanVersion INTEGER NOT NULL CHECK (BeatProductionPlanVersion > 0),
    MomentSetId TEXT NOT NULL,
    MomentSetVersion INTEGER NOT NULL CHECK (MomentSetVersion > 0),
    MomentId TEXT NOT NULL,
    MomentEnrichmentId TEXT NOT NULL,
    MomentEnrichmentRevision INTEGER NOT NULL CHECK (MomentEnrichmentRevision > 0),
    Decision TEXT NOT NULL CHECK (Decision IN ('Approved', 'Superseded', 'Revoked')),
    DecidedBy TEXT NOT NULL CHECK (length(trim(DecidedBy)) > 0),
    Note TEXT NULL,
    DecisionUtc TEXT NOT NULL,
    UNIQUE (ProductionGroupId, Version),
    FOREIGN KEY (ProductionGroupId) REFERENCES SceneImageProductionGroups(Id),
    FOREIGN KEY (SceneImageId) REFERENCES SceneImages(Id),
    FOREIGN KEY (MomentEnrichmentId) REFERENCES SceneMomentEnrichments(Id)
)
```

### `BackgroundCharacterProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE BackgroundCharacterProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `BaseStatProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `DefaultStatsJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `TargetGender` | TEXT |  | yes | 'Any' |  |
| `TargetRole` | TEXT |  | yes | 'Unknown' |  |

Indexes:
- `IX_BaseStatProfiles_Name`: `Name`

```sql
CREATE TABLE BaseStatProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    DefaultStatsJson TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, TargetGender TEXT NOT NULL DEFAULT 'Any', TargetRole TEXT NOT NULL DEFAULT 'Unknown')
```

### `CharacterBodyCards`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `CharacterProfileId` | TEXT | 1 |  |  |  |
| `BodyShape` | TEXT |  | yes | '' |  |
| `HeightBuild` | TEXT |  | yes | '' |  |
| `Skin` | TEXT |  | yes | '' |  |
| `BodyHair` | TEXT |  | yes | '' |  |
| `Tattoos` | TEXT |  | yes | '' |  |
| `ScarsMarks` | TEXT |  | yes | '' |  |
| `Version` | INTEGER |  | yes | 1 |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `PubicHair` | TEXT |  | yes | '' |  |
| `BodyAxesJson` | TEXT |  | yes | '{}' |  |
| `BodyText` | TEXT |  | yes | '' |  |
| `BodyFaceJson` | TEXT |  | yes | '{}' |  |
| `FaceText` | TEXT |  | yes | '' |  |

```sql
CREATE TABLE CharacterBodyCards (
    CharacterProfileId TEXT PRIMARY KEY,
    BodyShape TEXT NOT NULL DEFAULT '',
    HeightBuild TEXT NOT NULL DEFAULT '',
    Skin TEXT NOT NULL DEFAULT '',
    BodyHair TEXT NOT NULL DEFAULT '',
    Tattoos TEXT NOT NULL DEFAULT '',
    ScarsMarks TEXT NOT NULL DEFAULT '',
    Version INTEGER NOT NULL DEFAULT 1,
    UpdatedUtc TEXT NOT NULL
, PubicHair TEXT NOT NULL DEFAULT '', BodyAxesJson TEXT NOT NULL DEFAULT '{}', BodyText TEXT NOT NULL DEFAULT '', BodyFaceJson TEXT NOT NULL DEFAULT '{}', FaceText TEXT NOT NULL DEFAULT '')
```

### `CharacterIdentityAngleAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `AngleId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `InputArtifactId` | TEXT |  | yes |  |  |
| `OutputArtifactId` | TEXT |  | yes |  |  |
| `PromptText` | TEXT |  |  |  |  |
| `ResolvedModelId` | TEXT |  |  |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `MirrorDerived` | INTEGER |  | yes | 0 |  |
| `ManualOverrideApplied` | INTEGER |  | yes | 0 |  |
| `ManualOverrideReason` | TEXT |  |  |  |  |
| `ManualOverrideAuthor` | TEXT |  |  |  |  |
| `ManualOverrideUtc` | TEXT |  |  |  |  |
| `FailureReason` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `MeasurementJson` | TEXT |  |  |  |  |

Indexes:
- `IX_CharacterIdentityAngleAttempts_Angle`: `AngleId`, `AttemptNumber`

```sql
CREATE TABLE CharacterIdentityAngleAttempts (
    Id TEXT PRIMARY KEY, AngleId TEXT NOT NULL, AttemptNumber INTEGER NOT NULL,
    InputArtifactId TEXT NOT NULL, OutputArtifactId TEXT NOT NULL, PromptText TEXT NULL,
    ResolvedModelId TEXT NULL, Status INTEGER NOT NULL, MirrorDerived INTEGER NOT NULL DEFAULT 0,
    ManualOverrideApplied INTEGER NOT NULL DEFAULT 0, ManualOverrideReason TEXT NULL,
    ManualOverrideAuthor TEXT NULL, ManualOverrideUtc TEXT NULL,
    FailureReason TEXT NULL, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL
, MeasurementJson TEXT NULL)
```

### `CharacterIdentityAngles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `BuildId` | TEXT |  | yes |  |  |
| `View` | INTEGER |  | yes |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `InputArtifactId` | TEXT |  |  |  |  |
| `OutputArtifactId` | TEXT |  |  |  |  |
| `AcceptedAttemptId` | TEXT |  |  |  |  |
| `ResolvedPromptText` | TEXT |  |  |  |  |
| `ResolvedModelId` | TEXT |  |  |  |  |
| `FailureReason` | TEXT |  |  |  |  |
| `MirrorDerived` | INTEGER |  | yes | 0 |  |
| `ManualConfirmationRequired` | INTEGER |  | yes | 0 |  |
| `ManualConfirmed` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_CharacterIdentityAngles_Build`: `BuildId`, `View`

```sql
CREATE TABLE CharacterIdentityAngles (
    Id TEXT PRIMARY KEY, BuildId TEXT NOT NULL, View INTEGER NOT NULL, Status INTEGER NOT NULL,
    InputArtifactId TEXT NULL, OutputArtifactId TEXT NULL, AcceptedAttemptId TEXT NULL, ResolvedPromptText TEXT NULL,
    ResolvedModelId TEXT NULL, FailureReason TEXT NULL, MirrorDerived INTEGER NOT NULL DEFAULT 0,
    ManualConfirmationRequired INTEGER NOT NULL DEFAULT 0, ManualConfirmed INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL
)
```

### `CharacterIdentityBodyViews`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `BuildId` | TEXT |  | yes |  |  |
| `State` | INTEGER |  | yes |  |  |
| `BodyView` | INTEGER |  |  |  |  |
| `RotationDeg` | INTEGER |  |  |  |  |
| `PositionKey` | TEXT |  |  |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `InputArtifactId` | TEXT |  |  |  |  |
| `OutputArtifactId` | TEXT |  |  |  |  |
| `ResolvedPromptText` | TEXT |  |  |  |  |
| `ResolvedModelId` | TEXT |  |  |  |  |
| `FailureReason` | TEXT |  |  |  |  |
| `ManualOverrideApplied` | INTEGER |  | yes | 0 |  |
| `ManualOverrideReason` | TEXT |  |  |  |  |
| `ManualOverrideAuthor` | TEXT |  |  |  |  |
| `ManualOverrideUtc` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ShapeVerdict` | INTEGER |  | yes | 0 |  |
| `TattooVerdict` | INTEGER |  | yes | 0 |  |
| `SkinVerdict` | INTEGER |  | yes | 0 |  |
| `AnatomyVerdict` | INTEGER |  | yes | 0 |  |
| `FindingsNote` | TEXT |  |  |  |  |
| `ReviewedBy` | TEXT |  |  |  |  |
| `ReviewedUtc` | TEXT |  |  |  |  |
| `QualityRating` | INTEGER |  | yes | 0 |  |
| `QualityNotes` | TEXT |  |  |  |  |

Indexes:
- `IX_CharacterIdentityBodyViews_Build`: `BuildId`, `State`

```sql
CREATE TABLE CharacterIdentityBodyViews (
    Id TEXT PRIMARY KEY, BuildId TEXT NOT NULL, State INTEGER NOT NULL, BodyView INTEGER NULL,
    RotationDeg INTEGER NULL, PositionKey TEXT NULL, Status INTEGER NOT NULL,
    InputArtifactId TEXT NULL, OutputArtifactId TEXT NULL, ResolvedPromptText TEXT NULL,
    ResolvedModelId TEXT NULL, FailureReason TEXT NULL, ManualOverrideApplied INTEGER NOT NULL DEFAULT 0,
    ManualOverrideReason TEXT NULL, ManualOverrideAuthor TEXT NULL, ManualOverrideUtc TEXT NULL,
    CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL
, ShapeVerdict INTEGER NOT NULL DEFAULT 0, TattooVerdict INTEGER NOT NULL DEFAULT 0, SkinVerdict INTEGER NOT NULL DEFAULT 0, AnatomyVerdict INTEGER NOT NULL DEFAULT 0, FindingsNote TEXT NULL, ReviewedBy TEXT NULL, ReviewedUtc TEXT NULL, QualityRating INTEGER NOT NULL DEFAULT 0, QualityNotes TEXT NULL)
```

### `CharacterIdentityBuildSteps`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `BuildId` | TEXT |  | yes |  |  |
| `Step` | INTEGER |  | yes |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `InputArtifactId` | TEXT |  |  |  |  |
| `OutputArtifactId` | TEXT |  |  |  |  |
| `ResolvedPromptText` | TEXT |  |  |  |  |
| `ResolvedModelId` | TEXT |  |  |  |  |
| `FailureReason` | TEXT |  |  |  |  |
| `MirrorDerived` | INTEGER |  | yes | 0 |  |
| `ManualOverrideApplied` | INTEGER |  | yes | 0 |  |
| `ManualOverrideReason` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ManualOverrideAuthor` | TEXT |  |  |  |  |
| `ManualOverrideUtc` | TEXT |  |  |  |  |
| `MeasurementJson` | TEXT |  |  |  |  |
| `RawToolOutput` | TEXT |  |  |  |  |

Indexes:
- `IX_CharacterIdentityBuildSteps_Build`: `BuildId`, `Step`

```sql
CREATE TABLE CharacterIdentityBuildSteps (
    Id TEXT PRIMARY KEY,
    BuildId TEXT NOT NULL,
    Step INTEGER NOT NULL,
    Status INTEGER NOT NULL,
    InputArtifactId TEXT NULL,
    OutputArtifactId TEXT NULL,
    ResolvedPromptText TEXT NULL,
    ResolvedModelId TEXT NULL,
    FailureReason TEXT NULL,
    MirrorDerived INTEGER NOT NULL DEFAULT 0,
    ManualOverrideApplied INTEGER NOT NULL DEFAULT 0,
    ManualOverrideReason TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, ManualOverrideAuthor TEXT NULL, ManualOverrideUtc TEXT NULL, MeasurementJson TEXT NULL, RawToolOutput TEXT NULL)
```

### `CharacterIdentityBuilds`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  | yes |  |  |
| `BatchId` | TEXT |  |  |  |  |
| `CurrentStep` | INTEGER |  | yes |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `FrontContainerAssetId` | TEXT |  |  |  |  |
| `CanonicalFrontAssetId` | TEXT |  |  |  |  |
| `ProducedIdentityPackId` | TEXT |  |  |  |  |
| `TargetKind` | INTEGER |  | yes | 1 |  |

Indexes:
- `IX_CharacterIdentityBuilds_Character`: `CharacterProfileId`

```sql
CREATE TABLE CharacterIdentityBuilds (
    Id TEXT PRIMARY KEY,
    CharacterProfileId TEXT NOT NULL,
    BatchId TEXT NULL,
    CurrentStep INTEGER NOT NULL,
    Status INTEGER NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, FrontContainerAssetId TEXT NULL, CanonicalFrontAssetId TEXT NULL, ProducedIdentityPackId TEXT NULL, TargetKind INTEGER NOT NULL DEFAULT 1)
```

### `CharacterIdentityLinks`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `OwnerInstanceId` | TEXT | 1 |  |  |  |
| `CharacterTemplateId` | TEXT |  | yes |  |  |
| `LinkedBy` | TEXT |  |  |  |  |
| `LinkedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_CharacterIdentityLinks_Template`: `CharacterTemplateId`

```sql
CREATE TABLE CharacterIdentityLinks (
    OwnerInstanceId TEXT PRIMARY KEY,
    CharacterTemplateId TEXT NOT NULL,
    LinkedBy TEXT NULL,
    LinkedUtc TEXT NOT NULL
)
```

### `CharacterIdentityStepPlans`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Kind` | INTEGER | 1 | yes |  |  |
| `Step` | INTEGER | 2 | yes |  |  |
| `OrderIndex` | INTEGER |  | yes |  |  |
| `HandlerKey` | TEXT |  | yes |  |  |
| `TemplateKey` | TEXT |  |  |  |  |

```sql
CREATE TABLE CharacterIdentityStepPlans (
    Kind INTEGER NOT NULL,
    Step INTEGER NOT NULL,
    OrderIndex INTEGER NOT NULL,
    HandlerKey TEXT NOT NULL,
    TemplateKey TEXT NULL,
    PRIMARY KEY (Kind, Step)
)
```

### `CharacterImageIdentityPacks`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `DescriptorSnapshotJson` | TEXT |  | yes | '{}' |  |
| `CanonicalFaceAssetId` | TEXT |  |  |  |  |
| `SupersedesId` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `ApprovedUtc` | TEXT |  |  |  |  |
| `CanonicalFullBodyAssetId` | TEXT |  |  |  |  |
| `PackScope` | TEXT |  | yes | 'FaceOnly' |  |

Indexes:
- `IX_CharacterImageIdentityPacks_Profile`: `CharacterProfileId`, `Version`

```sql
CREATE TABLE CharacterImageIdentityPacks (
    Id TEXT PRIMARY KEY,
    CharacterProfileId TEXT NOT NULL,
    Version INTEGER NOT NULL CHECK (Version > 0),
    Status TEXT NOT NULL,
    DescriptorSnapshotJson TEXT NOT NULL DEFAULT '{}',
    CanonicalFaceAssetId TEXT NULL,
    SupersedesId TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    ApprovedUtc TEXT NULL, CanonicalFullBodyAssetId TEXT NULL, PackScope TEXT NOT NULL DEFAULT 'FaceOnly',
    UNIQUE (CharacterProfileId, Version)
)
```

### `CharacterLoraArtifacts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  | yes |  |  |
| `DatasetId` | TEXT |  | yes |  |  |
| `TrainingAttemptId` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `BaseModelId` | TEXT |  | yes |  |  |
| `BaseModelVersion` | TEXT |  | yes |  |  |
| `BaseModelSha256` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Sha256` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `TrainingAttemptId` → `CharacterLoraTrainingAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `DatasetId` → `CharacterLoraDatasets`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CharacterLoraArtifacts_CharacterStatus`: `CharacterProfileId`, `Status`, `Version`

```sql
CREATE TABLE CharacterLoraArtifacts (
    Id TEXT PRIMARY KEY, CharacterProfileId TEXT NOT NULL, DatasetId TEXT NOT NULL,
    TrainingAttemptId TEXT NOT NULL UNIQUE, Version INTEGER NOT NULL CHECK (Version > 0),
    BaseModelId TEXT NOT NULL, BaseModelVersion TEXT NOT NULL, BaseModelSha256 TEXT NOT NULL,
    Status TEXT NOT NULL, Sha256 TEXT NOT NULL, PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (DatasetId) REFERENCES CharacterLoraDatasets(Id) ON DELETE RESTRICT,
    FOREIGN KEY (TrainingAttemptId) REFERENCES CharacterLoraTrainingAttempts(Id) ON DELETE RESTRICT,
    UNIQUE (CharacterProfileId, BaseModelId, BaseModelVersion, Version)
)
```

### `CharacterLoraCurationPolicies`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `SeedPayloadJson` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE CharacterLoraCurationPolicies (
    Id TEXT PRIMARY KEY, CharacterProfileId TEXT NULL,
    PayloadJson TEXT NOT NULL, SeedPayloadJson TEXT NOT NULL, UpdatedUtc TEXT NOT NULL
)
```

### `CharacterLoraDatasetMembers`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `DatasetId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `SceneAssetId` | TEXT |  | yes |  |  |
| `SceneAssetVersion` | INTEGER |  | yes |  |  |
| `AssetSha256` | TEXT |  | yes |  |  |
| `Role` | TEXT |  | yes |  |  |
| `Split` | TEXT |  | yes |  |  |
| `CurationStatus` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |

Foreign keys:
- `SceneAssetId` → `SceneAssets`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `DatasetId` → `CharacterLoraDatasets`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CharacterLoraDatasetMembers_Asset`: `SceneAssetId`

```sql
CREATE TABLE CharacterLoraDatasetMembers (
    Id TEXT PRIMARY KEY, DatasetId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    SceneAssetId TEXT NOT NULL, SceneAssetVersion INTEGER NOT NULL CHECK (SceneAssetVersion > 0),
    AssetSha256 TEXT NOT NULL, Role TEXT NOT NULL, Split TEXT NOT NULL,
    CurationStatus TEXT NOT NULL, PayloadJson TEXT NOT NULL,
    FOREIGN KEY (DatasetId) REFERENCES CharacterLoraDatasets(Id) ON DELETE RESTRICT,
    FOREIGN KEY (SceneAssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT,
    UNIQUE (DatasetId, Ordinal), UNIQUE (DatasetId, SceneAssetId)
)
```

### `CharacterLoraDatasets`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  | yes |  |  |
| `IdentityPackId` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `TargetModelFamily` | TEXT |  | yes |  |  |
| `ManifestSha256` | TEXT |  |  |  |  |
| `SupersedesId` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `FrozenUtc` | TEXT |  |  |  |  |

Foreign keys:
- `SupersedesId` → `CharacterLoraDatasets`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CharacterLoraDatasets_Character`: `CharacterProfileId`, `TargetModelFamily`, `Status`, `Version`

```sql
CREATE TABLE CharacterLoraDatasets (
    Id TEXT PRIMARY KEY, CharacterProfileId TEXT NOT NULL, IdentityPackId TEXT NOT NULL,
    Version INTEGER NOT NULL CHECK (Version > 0), Status TEXT NOT NULL,
    TargetModelFamily TEXT NOT NULL, ManifestSha256 TEXT NULL, SupersedesId TEXT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL, FrozenUtc TEXT NULL,
    FOREIGN KEY (SupersedesId) REFERENCES CharacterLoraDatasets(Id) ON DELETE RESTRICT,
    UNIQUE (CharacterProfileId, TargetModelFamily, Version)
)
```

### `CharacterLoraTrainingAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `TrainingJobId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ConcurrencyVersion` | INTEGER |  | yes |  |  |
| `ProviderKey` | TEXT |  |  |  |  |
| `ProviderRequestId` | TEXT |  |  |  |  |
| `OutputSha256` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `TrainingJobId` → `CharacterLoraTrainingJobs`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CharacterLoraTrainingAttempts_Job`: `TrainingJobId`, `AttemptNumber`

```sql
CREATE TABLE CharacterLoraTrainingAttempts (
    Id TEXT PRIMARY KEY, TrainingJobId TEXT NOT NULL,
    AttemptNumber INTEGER NOT NULL CHECK (AttemptNumber > 0), Status TEXT NOT NULL,
    ConcurrencyVersion INTEGER NOT NULL CHECK (ConcurrencyVersion > 0),
    ProviderKey TEXT NULL, ProviderRequestId TEXT NULL, OutputSha256 TEXT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (TrainingJobId) REFERENCES CharacterLoraTrainingJobs(Id) ON DELETE RESTRICT,
    UNIQUE (TrainingJobId, AttemptNumber), UNIQUE (ProviderKey, ProviderRequestId)
)
```

### `CharacterLoraTrainingJobs`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `DatasetId` | TEXT |  | yes |  |  |
| `TrainingProfileId` | TEXT |  | yes |  |  |
| `BaseModelId` | TEXT |  | yes |  |  |
| `BaseModelVersion` | TEXT |  | yes |  |  |
| `BaseModelSha256` | TEXT |  | yes |  |  |
| `TrainerId` | TEXT |  | yes |  |  |
| `TrainerVersion` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ConcurrencyVersion` | INTEGER |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `DatasetId` → `CharacterLoraDatasets`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CharacterLoraTrainingJobs_Dataset`: `DatasetId`, `Status`, `CreatedUtc`

```sql
CREATE TABLE CharacterLoraTrainingJobs (
    Id TEXT PRIMARY KEY, DatasetId TEXT NOT NULL, TrainingProfileId TEXT NOT NULL,
    BaseModelId TEXT NOT NULL, BaseModelVersion TEXT NOT NULL, BaseModelSha256 TEXT NOT NULL,
    TrainerId TEXT NOT NULL, TrainerVersion TEXT NOT NULL, Status TEXT NOT NULL,
    ConcurrencyVersion INTEGER NOT NULL CHECK (ConcurrencyVersion > 0),
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (DatasetId) REFERENCES CharacterLoraDatasets(Id) ON DELETE RESTRICT
)
```

### `CharacterLoraTrainingProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Enabled` | INTEGER |  | yes |  |  |
| `TargetModelFamily` | TEXT |  | yes |  |  |
| `BaseModelId` | TEXT |  | yes |  |  |
| `BaseModelVersion` | TEXT |  | yes |  |  |
| `BaseModelSha256` | TEXT |  | yes |  |  |
| `TrainerId` | TEXT |  | yes |  |  |
| `TrainerVersion` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `QualifiedUtc` | TEXT |  |  |  |  |

Indexes:
- `IX_CharacterLoraTrainingProfiles_Qualified`: `TargetModelFamily`, `Status`, `Enabled`, `Version`

```sql
CREATE TABLE CharacterLoraTrainingProfiles (
    Id TEXT PRIMARY KEY, Name TEXT NOT NULL, Version INTEGER NOT NULL CHECK (Version > 0),
    Status TEXT NOT NULL, Enabled INTEGER NOT NULL CHECK (Enabled IN (0, 1)),
    TargetModelFamily TEXT NOT NULL, BaseModelId TEXT NOT NULL,
    BaseModelVersion TEXT NOT NULL, BaseModelSha256 TEXT NOT NULL,
    TrainerId TEXT NOT NULL, TrainerVersion TEXT NOT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL, QualifiedUtc TEXT NULL,
    UNIQUE (Name, Version)
)
```

### `CharacterProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `TargetGender` | TEXT |  | yes | 'Any' |  |
| `TargetRole` | TEXT |  | yes | 'Any' |  |
| `CharacterStatsJson` | TEXT |  | yes | '{}' |  |
| `EncounterStatsJson` | TEXT |  | yes | '{}' |  |
| `AdditionalNotes` | TEXT |  | yes | '' |  |
| `FullOverride` | INTEGER |  | yes | 0 |  |
| `IsSeeded` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE CharacterProfiles (
    Id                  TEXT NOT NULL PRIMARY KEY,
    Name                TEXT NOT NULL,
    Description         TEXT NOT NULL DEFAULT '',
    TargetGender        TEXT NOT NULL DEFAULT 'Any',
    TargetRole          TEXT NOT NULL DEFAULT 'Any',
    CharacterStatsJson  TEXT NOT NULL DEFAULT '{}',
    EncounterStatsJson  TEXT NOT NULL DEFAULT '{}',
    AdditionalNotes     TEXT NOT NULL DEFAULT '',
    FullOverride        INTEGER NOT NULL DEFAULT 0,
    IsSeeded            INTEGER NOT NULL DEFAULT 0,
    CreatedUtc          TEXT NOT NULL,
    UpdatedUtc          TEXT NOT NULL
)
```

### `CharacterWardrobeLinks`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterTemplateId` | TEXT |  | yes |  |  |
| `SceneAssetId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `ContextNote` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `SceneAssetId` → `SceneAssets`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CharacterWardrobeLinks_Asset`: `SceneAssetId`
- `IX_CharacterWardrobeLinks_Character`: `CharacterTemplateId`, `Ordinal`

```sql
CREATE TABLE CharacterWardrobeLinks (
    Id                  TEXT PRIMARY KEY,
    CharacterTemplateId TEXT NOT NULL,
    SceneAssetId        TEXT NOT NULL,
    Ordinal             INTEGER NOT NULL CHECK (Ordinal >= 0),
    ContextNote         TEXT NULL,
    CreatedUtc          TEXT NOT NULL,
    UNIQUE (CharacterTemplateId, SceneAssetId),
    FOREIGN KEY (SceneAssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT
)
```

### `ClimaxBeatEntries`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `BeatCode` | TEXT | 1 |  |  |  |
| `StageNumber` | INTEGER |  | yes |  |  |
| `StageName` | TEXT |  | yes |  |  |
| `SubBeatName` | TEXT |  | yes |  |  |
| `HintsJson` | TEXT |  | yes | '[]' |  |
| `NextBeatCode` | TEXT |  |  |  |  |
| `MinTurnsBeforeAdvance` | INTEGER |  | yes | 1 |  |

```sql
CREATE TABLE ClimaxBeatEntries (
    BeatCode TEXT PRIMARY KEY,
    StageNumber INTEGER NOT NULL,
    StageName TEXT NOT NULL,
    SubBeatName TEXT NOT NULL,
    HintsJson TEXT NOT NULL DEFAULT '[]',
    NextBeatCode TEXT NULL,
    MinTurnsBeforeAdvance INTEGER NOT NULL DEFAULT 1
)
```

### `CompiledMediaBriefs`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `MediaKind` | TEXT |  | yes |  |  |
| `TargetProfileId` | TEXT |  | yes |  |  |
| `TargetProfileVersion` | TEXT |  | yes |  |  |
| `FamilyKey` | TEXT |  | yes |  |  |
| `CompilerKey` | TEXT |  | yes |  |  |
| `CompilerVersion` | TEXT |  | yes |  |  |
| `ProviderRequestContractVersion` | TEXT |  | yes |  |  |
| `CatalogueId` | TEXT |  | yes |  |  |
| `BeatId` | TEXT |  | yes |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `BeatProductionPlanVersion` | INTEGER |  | yes |  |  |
| `MomentSetId` | TEXT |  | yes |  |  |
| `MomentSetVersion` | INTEGER |  | yes |  |  |
| `MomentId` | TEXT |  | yes |  |  |
| `MomentEnrichmentId` | TEXT |  | yes |  |  |
| `MomentEnrichmentRevision` | INTEGER |  | yes |  |  |
| `CanonicalSourceIdsJson` | TEXT |  | yes |  |  |
| `SemanticInputSnapshotJson` | TEXT |  | yes |  |  |
| `ProviderRequestSnapshotJson` | TEXT |  | yes |  |  |
| `RequiredIntentCoverageJson` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ErrorCode` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_CompiledMediaBriefs_Plan`: `BeatProductionPlanId`, `CreatedUtc`
- `IX_CompiledMediaBriefs_Enrichment`: `MomentEnrichmentId`, `CreatedUtc`

```sql
CREATE TABLE CompiledMediaBriefs (
    Id TEXT PRIMARY KEY, MediaKind TEXT NOT NULL, TargetProfileId TEXT NOT NULL,
    TargetProfileVersion TEXT NOT NULL, FamilyKey TEXT NOT NULL, CompilerKey TEXT NOT NULL,
    CompilerVersion TEXT NOT NULL, ProviderRequestContractVersion TEXT NOT NULL,
    CatalogueId TEXT NOT NULL, BeatId TEXT NOT NULL, BeatProductionPlanId TEXT NOT NULL,
    BeatProductionPlanVersion INTEGER NOT NULL, MomentSetId TEXT NOT NULL,
    MomentSetVersion INTEGER NOT NULL, MomentId TEXT NOT NULL, MomentEnrichmentId TEXT NOT NULL,
    MomentEnrichmentRevision INTEGER NOT NULL, CanonicalSourceIdsJson TEXT NOT NULL,
    SemanticInputSnapshotJson TEXT NOT NULL, ProviderRequestSnapshotJson TEXT NOT NULL,
    RequiredIntentCoverageJson TEXT NOT NULL, Status TEXT NOT NULL, ErrorCode TEXT NULL,
    ErrorMessage TEXT NULL, CreatedUtc TEXT NOT NULL, CompletedUtc TEXT NOT NULL
)
```

### `CompiledMediaRequests`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `IntentSnapshotId` | TEXT |  | yes |  |  |
| `CapabilityProfileId` | TEXT |  | yes |  |  |
| `CapabilityCellId` | TEXT |  | yes |  |  |
| `CompilerId` | TEXT |  | yes |  |  |
| `CompilerVersion` | TEXT |  | yes |  |  |
| `RequestSchemaVersion` | TEXT |  | yes |  |  |
| `ProviderKey` | TEXT |  | yes |  |  |
| `ModelId` | TEXT |  | yes |  |  |
| `ModelVersion` | TEXT |  | yes |  |  |
| `WorkflowRevision` | TEXT |  | yes |  |  |
| `ContentHash` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CapabilityCellId` → `MediaCapabilityCells`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CapabilityProfileId` → `MediaCapabilityProfiles`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `IntentSnapshotId` → `ProductionIntentSnapshots`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_CompiledMediaRequests_Intent`: `IntentSnapshotId`, `CreatedUtc`

```sql
CREATE TABLE CompiledMediaRequests (
    Id TEXT PRIMARY KEY, IntentSnapshotId TEXT NOT NULL, CapabilityProfileId TEXT NOT NULL,
    CapabilityCellId TEXT NOT NULL, CompilerId TEXT NOT NULL, CompilerVersion TEXT NOT NULL,
    RequestSchemaVersion TEXT NOT NULL, ProviderKey TEXT NOT NULL, ModelId TEXT NOT NULL,
    ModelVersion TEXT NOT NULL, WorkflowRevision TEXT NOT NULL, ContentHash TEXT NOT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (IntentSnapshotId) REFERENCES ProductionIntentSnapshots(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CapabilityProfileId) REFERENCES MediaCapabilityProfiles(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CapabilityCellId) REFERENCES MediaCapabilityCells(Id) ON DELETE RESTRICT,
    UNIQUE (IntentSnapshotId, CapabilityProfileId, CapabilityCellId, ContentHash)
)
```

### `DatabaseBackups`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `DisplayName` | TEXT |  | yes |  |  |
| `FileName` | TEXT |  | yes |  |  |
| `RelativePath` | TEXT |  | yes |  |  |
| `FileSizeBytes` | INTEGER |  | yes |  |  |
| `TriggeredBy` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_DatabaseBackups_CreatedUtc`: `CreatedUtc`

```sql
CREATE TABLE DatabaseBackups (
    Id TEXT PRIMARY KEY,
    DisplayName TEXT NOT NULL,
    FileName TEXT NOT NULL,
    RelativePath TEXT NOT NULL,
    FileSizeBytes INTEGER NOT NULL,
    TriggeredBy TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL
)
```

### `DramaBeliefs`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `HolderId` | TEXT | 2 | yes |  |  |
| `PropositionKey` | TEXT | 3 | yes |  |  |
| `BelievedValue` | INTEGER |  | yes |  |  |
| `Confidence` | TEXT |  | yes |  |  |
| `Level` | INTEGER |  | yes |  |  |
| `AboutAgentId` | TEXT |  |  |  |  |
| `Pretence` | TEXT |  | yes |  |  |
| `SourceFactId` | TEXT |  |  |  |  |
| `StepIndex` | INTEGER |  | yes |  |  |

```sql
CREATE TABLE DramaBeliefs (
    SessionId TEXT NOT NULL,
    HolderId TEXT NOT NULL,
    PropositionKey TEXT NOT NULL,
    BelievedValue INTEGER NOT NULL,
    Confidence TEXT NOT NULL,
    Level INTEGER NOT NULL,
    AboutAgentId TEXT NULL,
    Pretence TEXT NOT NULL,
    SourceFactId TEXT NULL,
    StepIndex INTEGER NOT NULL,
    PRIMARY KEY (SessionId, HolderId, PropositionKey)
)
```

### `DramaCatalogEntries`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Kind` | TEXT | 1 | yes |  |  |
| `EntryId` | TEXT | 2 | yes |  |  |
| `Version` | INTEGER | 4 | yes |  |  |
| `Scope` | TEXT | 3 | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Origin` | TEXT |  | yes |  |  |
| `PackVersion` | TEXT |  |  |  |  |
| `Title` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `SourceJson` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `PayloadHash` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `CreatedBy` | TEXT |  | yes |  |  |

Indexes:
- `IX_DramaCatalogEntries_Kind_Scope_Status`: `Kind`, `Scope`, `Status`

```sql
CREATE TABLE DramaCatalogEntries (
    Kind TEXT NOT NULL,
    EntryId TEXT NOT NULL,
    Version INTEGER NOT NULL,
    Scope TEXT NOT NULL,
    Status TEXT NOT NULL,
    Origin TEXT NOT NULL,
    PackVersion TEXT NULL,
    Title TEXT NOT NULL,
    Description TEXT NOT NULL,
    SourceJson TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    PayloadHash TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    CreatedBy TEXT NOT NULL,
    PRIMARY KEY (Kind, EntryId, Scope, Version)
)
```

### `DramaContentPackState`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `PackId` | TEXT | 1 | yes |  |  |
| `PackVersion` | TEXT |  | yes |  |  |
| `PackHash` | TEXT |  | yes |  |  |
| `AppliedUtc` | TEXT |  | yes |  |  |
| `ReportJson` | TEXT |  | yes |  |  |

```sql
CREATE TABLE DramaContentPackState (
    PackId TEXT NOT NULL PRIMARY KEY,
    PackVersion TEXT NOT NULL,
    PackHash TEXT NOT NULL,
    AppliedUtc TEXT NOT NULL,
    ReportJson TEXT NOT NULL
)
```

### `DramaFacts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `FactId` | TEXT | 2 | yes |  |  |
| `SessionId` | TEXT | 1 | yes |  |  |
| `StepIndex` | INTEGER |  | yes |  |  |
| `FactTypeId` | TEXT |  | yes |  |  |
| `ArgsJson` | TEXT |  | yes |  |  |
| `Provenance` | TEXT |  | yes |  |  |
| `Channel` | TEXT |  | yes |  |  |
| `Truth` | INTEGER |  | yes |  |  |
| `ClockMinute` | INTEGER |  | yes |  |  |
| `IsMilestone` | INTEGER |  | yes |  |  |
| `PlannedCheckId` | TEXT |  |  |  |  |
| `EvidenceSpan` | TEXT |  |  |  |  |

Indexes:
- `IX_DramaFacts_Session_Type`: `SessionId`, `FactTypeId`, `StepIndex`

```sql
CREATE TABLE "DramaFacts" (
    FactId TEXT NOT NULL,
    SessionId TEXT NOT NULL,
    StepIndex INTEGER NOT NULL,
    FactTypeId TEXT NOT NULL,
    ArgsJson TEXT NOT NULL,
    Provenance TEXT NOT NULL,
    Channel TEXT NOT NULL,
    Truth INTEGER NOT NULL,
    ClockMinute INTEGER NOT NULL,
    IsMilestone INTEGER NOT NULL,
    PlannedCheckId TEXT NULL,
    EvidenceSpan TEXT NULL,
    PRIMARY KEY (SessionId, FactId)
)
```

### `DramaGenesisSeeds`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Mode` | TEXT |  | yes |  |  |
| `SeedJson` | TEXT |  | yes |  |  |
| `DiagnosticsJson` | TEXT |  | yes |  |  |
| `AcceptedBy` | TEXT |  |  |  |  |
| `AcceptedUtc` | TEXT |  |  |  |  |
| `DerivedFromSessionId` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE DramaGenesisSeeds (
    SessionId TEXT NOT NULL PRIMARY KEY,
    Status TEXT NOT NULL,
    Mode TEXT NOT NULL,
    SeedJson TEXT NOT NULL,
    DiagnosticsJson TEXT NOT NULL,
    AcceptedBy TEXT NULL,
    AcceptedUtc TEXT NULL,
    DerivedFromSessionId TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `DramaLlmCalls`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `CallId` | TEXT | 1 | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `StepId` | TEXT |  | yes |  |  |
| `Role` | TEXT |  | yes |  |  |
| `Purpose` | TEXT |  | yes |  |  |
| `Attempt` | INTEGER |  | yes |  |  |
| `ModelIdentifier` | TEXT |  | yes |  |  |
| `ProviderName` | TEXT |  | yes |  |  |
| `RequestJson` | TEXT |  |  |  |  |
| `ResponseText` | TEXT |  | yes |  |  |
| `ParsedJson` | TEXT |  |  |  |  |
| `DurationMs` | INTEGER |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `CompactedUtc` | TEXT |  |  |  |  |

Indexes:
- `IX_DramaLlmCalls_Session_Step`: `SessionId`, `StepId`

```sql
CREATE TABLE DramaLlmCalls (
    CallId TEXT NOT NULL PRIMARY KEY,
    SessionId TEXT NOT NULL,
    StepId TEXT NOT NULL,
    Role TEXT NOT NULL,
    Purpose TEXT NOT NULL,
    Attempt INTEGER NOT NULL,
    ModelIdentifier TEXT NOT NULL,
    ProviderName TEXT NOT NULL,
    RequestJson TEXT NULL,
    ResponseText TEXT NOT NULL,
    ParsedJson TEXT NULL,
    DurationMs INTEGER NOT NULL,
    CreatedUtc TEXT NOT NULL,
    CompactedUtc TEXT NULL
)
```

### `DramaSessions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `ScenarioId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `SeedValue` | INTEGER |  | yes |  |  |
| `PinnedCatalogJson` | TEXT |  | yes |  |  |
| `SettingsJson` | TEXT |  | yes |  |  |
| `HeadStepIndex` | INTEGER |  | yes |  |  |
| `HeadStateHash` | TEXT |  |  |  |  |
| `ProjectionStepIndex` | INTEGER |  | yes |  |  |
| `CompletionJson` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ResolvedSetupJson` | TEXT |  | yes | '' |  |
| `CompletionCleared` | INTEGER |  | yes | 0 |  |
| `EngineSchemaVersion` | INTEGER |  | yes | 1 |  |

Indexes:
- `IX_DramaSessions_Scenario`: `ScenarioId`

```sql
CREATE TABLE DramaSessions (
    SessionId TEXT NOT NULL PRIMARY KEY,
    ScenarioId TEXT NOT NULL,
    Status TEXT NOT NULL,
    SeedValue INTEGER NOT NULL,
    PinnedCatalogJson TEXT NOT NULL,
    SettingsJson TEXT NOT NULL,
    HeadStepIndex INTEGER NOT NULL,
    HeadStateHash TEXT NULL,
    ProjectionStepIndex INTEGER NOT NULL,
    CompletionJson TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, ResolvedSetupJson TEXT NOT NULL DEFAULT '', CompletionCleared INTEGER NOT NULL DEFAULT 0, EngineSchemaVersion INTEGER NOT NULL DEFAULT 1)
```

### `DramaStateSnapshots`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `StepIndex` | INTEGER | 2 | yes |  |  |
| `StateHash` | TEXT |  | yes |  |  |
| `StateJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE DramaStateSnapshots (
    SessionId TEXT NOT NULL,
    StepIndex INTEGER NOT NULL,
    StateHash TEXT NOT NULL,
    StateJson TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    PRIMARY KEY (SessionId, StepIndex)
)
```

### `DramaSteps`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `StepId` | TEXT | 1 | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `StepIndex` | INTEGER |  | yes |  |  |
| `Attempt` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `ParentStepId` | TEXT |  |  |  |  |
| `InputJson` | TEXT |  | yes |  |  |
| `PlanJson` | TEXT |  |  |  |  |
| `IntentionsJson` | TEXT |  |  |  |  |
| `EligibilityJson` | TEXT |  |  |  |  |
| `DrawsJson` | TEXT |  | yes |  |  |
| `RendersJson` | TEXT |  |  |  |  |
| `VerificationJson` | TEXT |  |  |  |  |
| `FactsJson` | TEXT |  |  |  |  |
| `DeltasJson` | TEXT |  |  |  |  |
| `ClockStart` | INTEGER |  |  |  |  |
| `ClockEnd` | INTEGER |  |  |  |  |
| `StateHashBefore` | TEXT |  |  |  |  |
| `StateHashAfter` | TEXT |  |  |  |  |
| `FailureJson` | TEXT |  |  |  |  |
| `TurnId` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_DramaSteps_Session`: `SessionId`, `StepIndex`, `Attempt`
- `UX_DramaSteps_Committed` (unique, partial): `SessionId`, `StepIndex`

```sql
CREATE TABLE DramaSteps (
    StepId TEXT NOT NULL PRIMARY KEY,
    SessionId TEXT NOT NULL,
    StepIndex INTEGER NOT NULL,
    Attempt INTEGER NOT NULL,
    Status TEXT NOT NULL,
    Kind TEXT NOT NULL,
    ParentStepId TEXT NULL,
    InputJson TEXT NOT NULL,
    PlanJson TEXT NULL,
    IntentionsJson TEXT NULL,
    EligibilityJson TEXT NULL,
    DrawsJson TEXT NOT NULL,
    RendersJson TEXT NULL,
    VerificationJson TEXT NULL,
    FactsJson TEXT NULL,
    DeltasJson TEXT NULL,
    ClockStart INTEGER NULL,
    ClockEnd INTEGER NULL,
    StateHashBefore TEXT NULL,
    StateHashAfter TEXT NULL,
    FailureJson TEXT NULL,
    TurnId TEXT NULL,
    CreatedUtc TEXT NOT NULL
)
```

### `DurableBackgroundJobs`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `JobType` | TEXT |  | yes |  |  |
| `Lane` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `DedupeKey` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `AttemptCount` | INTEGER |  | yes |  |  |
| `MaxAttempts` | INTEGER |  | yes |  |  |
| `NextAttemptUtc` | TEXT |  |  |  |  |
| `LeaseOwner` | TEXT |  |  |  |  |
| `LeaseExpiresUtc` | TEXT |  |  |  |  |
| `ErrorCode` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |

Indexes:
- `IX_DurableBackgroundJobs_Lease`: `Status`, `LeaseExpiresUtc`
- `IX_DurableBackgroundJobs_Claim`: `Lane`, `Status`, `NextAttemptUtc`, `CreatedUtc`
- `UX_DurableBackgroundJobs_ActiveDedupe` (unique, partial): `DedupeKey`

```sql
CREATE TABLE DurableBackgroundJobs (
    Id TEXT PRIMARY KEY,
    JobType TEXT NOT NULL,
    Lane TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    DedupeKey TEXT NOT NULL,
    Status TEXT NOT NULL,
    AttemptCount INTEGER NOT NULL,
    MaxAttempts INTEGER NOT NULL,
    NextAttemptUtc TEXT NULL,
    LeaseOwner TEXT NULL,
    LeaseExpiresUtc TEXT NULL,
    ErrorCode TEXT NULL,
    ErrorMessage TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    CompletedUtc TEXT NULL
)
```

### `FunctionModelDefaults`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `FunctionName` | TEXT |  | yes |  |  |
| `ModelId` | TEXT |  | yes |  |  |
| `Temperature` | REAL |  | yes | 0.7 |  |
| `TopP` | REAL |  | yes | 0.9 |  |
| `MaxTokens` | INTEGER |  | yes | 500 |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `MaxConcurrentJobs` | INTEGER |  |  |  |  |
| `ThinkingMode` | INTEGER |  | yes | 0 |  |
| `DurableJobLeaseSeconds` | INTEGER |  |  |  |  |
| `DurableJobPollIntervalMilliseconds` | INTEGER |  |  |  |  |
| `TransientRetryCount` | INTEGER |  |  |  |  |
| `TransientRetryDelaysSecondsJson` | TEXT |  |  |  |  |
| `DiagnosticsRetentionDays` | INTEGER |  |  |  |  |
| `MaximumCatalogueEntries` | INTEGER |  |  |  |  |
| `PresencePenalty` | REAL |  |  |  |  |

Foreign keys:
- `ModelId` → `RegisteredModels`(`Id`) (on update NO ACTION, on delete NO ACTION)

```sql
CREATE TABLE FunctionModelDefaults (
    Id TEXT PRIMARY KEY NOT NULL,
    FunctionName TEXT NOT NULL UNIQUE,
    ModelId TEXT NOT NULL,
    Temperature REAL NOT NULL DEFAULT 0.7,
    TopP REAL NOT NULL DEFAULT 0.9,
    MaxTokens INTEGER NOT NULL DEFAULT 500,
    UpdatedUtc TEXT NOT NULL, MaxConcurrentJobs INTEGER NULL, ThinkingMode INTEGER NOT NULL DEFAULT 0, DurableJobLeaseSeconds INTEGER NULL, DurableJobPollIntervalMilliseconds INTEGER NULL, TransientRetryCount INTEGER NULL, TransientRetryDelaysSecondsJson TEXT NULL, DiagnosticsRetentionDays INTEGER NULL, MaximumCatalogueEntries INTEGER NULL, PresencePenalty REAL NULL,
    FOREIGN KEY (ModelId) REFERENCES RegisteredModels(Id)
)
```

### `HealthCheckResults`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `EntityType` | INTEGER |  | yes |  |  |
| `EntityId` | TEXT |  | yes |  |  |
| `EntityName` | TEXT |  | yes |  |  |
| `ProviderName` | TEXT |  | yes |  |  |
| `IsHealthy` | INTEGER |  | yes | 0 |  |
| `Message` | TEXT |  | yes | '' |  |
| `CheckedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE HealthCheckResults (
    Id TEXT PRIMARY KEY NOT NULL,
    EntityType INTEGER NOT NULL,
    EntityId TEXT NOT NULL,
    EntityName TEXT NOT NULL,
    ProviderName TEXT NOT NULL,
    IsHealthy INTEGER NOT NULL DEFAULT 0,
    Message TEXT NOT NULL DEFAULT '',
    CheckedUtc TEXT NOT NULL
)
```

### `HusbandAwarenessProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `AwarenessLevel` | INTEGER |  | yes | 0 |  |
| `AcceptanceLevel` | INTEGER |  | yes | 0 |  |
| `VoyeurismLevel` | INTEGER |  | yes | 0 |  |
| `ParticipationLevel` | INTEGER |  | yes | 0 |  |
| `HumiliationDesire` | INTEGER |  | yes | 0 |  |
| `EncouragementLevel` | INTEGER |  | yes | 0 |  |
| `RiskTolerance` | INTEGER |  | yes | 0 |  |
| `Notes` | TEXT |  | yes | '' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_HusbandAwarenessProfiles_Name`: `Name`

```sql
CREATE TABLE HusbandAwarenessProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    AwarenessLevel INTEGER NOT NULL DEFAULT 0,
    AcceptanceLevel INTEGER NOT NULL DEFAULT 0,
    VoyeurismLevel INTEGER NOT NULL DEFAULT 0,
    ParticipationLevel INTEGER NOT NULL DEFAULT 0,
    HumiliationDesire INTEGER NOT NULL DEFAULT 0,
    EncouragementLevel INTEGER NOT NULL DEFAULT 0,
    RiskTolerance INTEGER NOT NULL DEFAULT 0,
    Notes TEXT NOT NULL DEFAULT '',
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `IdentityStrategyBindings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CompiledRequestId` | TEXT |  | yes |  |  |
| `ActorKey` | TEXT |  | yes |  |  |
| `StrategyKind` | TEXT |  | yes |  |  |
| `CapabilityProfileId` | TEXT |  | yes |  |  |
| `CapabilityCellId` | TEXT |  | yes |  |  |
| `LoraArtifactId` | TEXT |  |  |  |  |
| `LoraArtifactSha256` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `LoraArtifactId` → `CharacterLoraArtifacts`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CapabilityCellId` → `MediaCapabilityCells`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CapabilityProfileId` → `MediaCapabilityProfiles`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CompiledRequestId` → `CompiledMediaRequests`(`Id`) (on update NO ACTION, on delete RESTRICT)

```sql
CREATE TABLE IdentityStrategyBindings (
    Id TEXT PRIMARY KEY, CompiledRequestId TEXT NOT NULL, ActorKey TEXT NOT NULL,
    StrategyKind TEXT NOT NULL, CapabilityProfileId TEXT NOT NULL, CapabilityCellId TEXT NOT NULL,
    LoraArtifactId TEXT NULL, LoraArtifactSha256 TEXT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (CompiledRequestId) REFERENCES CompiledMediaRequests(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CapabilityProfileId) REFERENCES MediaCapabilityProfiles(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CapabilityCellId) REFERENCES MediaCapabilityCells(Id) ON DELETE RESTRICT,
    FOREIGN KEY (LoraArtifactId) REFERENCES CharacterLoraArtifacts(Id) ON DELETE RESTRICT,
    UNIQUE (CompiledRequestId, ActorKey)
)
```

### `ImageCompilerProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CheckpointIdentifier` | TEXT |  | yes |  |  |
| `DisplayName` | TEXT |  | yes |  |  |
| `Family` | INTEGER |  | yes |  |  |
| `PromptDialect` | INTEGER |  | yes |  |  |
| `MinChars` | INTEGER |  | yes |  |  |
| `MaxChars` | INTEGER |  | yes |  |  |
| `MaxTokens` | INTEGER |  | yes |  |  |
| `RequiredComponentsJson` | TEXT |  | yes | '[]' |  |
| `ForbiddenTokensJson` | TEXT |  | yes | '[]' |  |
| `PoseInText` | INTEGER |  | yes |  |  |
| `Negative` | TEXT |  | yes | '' |  |
| `NegativeSource` | TEXT |  |  |  |  |
| `SettingsEnvelopeJson` | TEXT |  | yes | '{}' |  |
| `SystemPrompt` | TEXT |  | yes | '' |  |
| `ExamplesJson` | TEXT |  | yes | '[]' |  |
| `ResearchSource` | TEXT |  | yes | '' |  |
| `Version` | INTEGER |  | yes | 1 |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ImageCompilerProfiles_Checkpoint` (unique): `CheckpointIdentifier`

```sql
CREATE TABLE ImageCompilerProfiles (
    Id TEXT PRIMARY KEY,
    CheckpointIdentifier TEXT NOT NULL,
    DisplayName TEXT NOT NULL,
    Family INTEGER NOT NULL,
    PromptDialect INTEGER NOT NULL,
    MinChars INTEGER NOT NULL,
    MaxChars INTEGER NOT NULL,
    MaxTokens INTEGER NOT NULL,
    RequiredComponentsJson TEXT NOT NULL DEFAULT '[]',
    ForbiddenTokensJson TEXT NOT NULL DEFAULT '[]',
    PoseInText INTEGER NOT NULL,
    Negative TEXT NOT NULL DEFAULT '',
    NegativeSource TEXT NULL,
    SettingsEnvelopeJson TEXT NOT NULL DEFAULT '{}',
    SystemPrompt TEXT NOT NULL DEFAULT '',
    ExamplesJson TEXT NOT NULL DEFAULT '[]',
    ResearchSource TEXT NOT NULL DEFAULT '',
    Version INTEGER NOT NULL DEFAULT 1,
    UpdatedUtc TEXT NOT NULL
)
```

### `ImageRunCells`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `RunId` | TEXT |  | yes |  |  |
| `SuiteId` | TEXT |  | yes |  |  |
| `CellId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `Name` | TEXT |  | yes | '' |  |
| `CheckpointProfileId` | TEXT |  |  |  |  |
| `UserDirection` | TEXT |  | yes | '' |  |
| `ExpectedPrompt` | TEXT |  | yes | '' |  |
| `BindingsJson` | TEXT |  | yes | '[]' |  |
| `SeedJson` | TEXT |  | yes | '{}' |  |
| `SettingsJson` | TEXT |  | yes | '{}' |  |
| `GatesJson` | TEXT |  | yes | '[]' |  |
| `CompilerLlmJson` | TEXT |  | yes | '{}' |  |
| `SimilarityTolerance` | REAL |  |  |  |  |
| `ResolvedCheckpoint` | TEXT |  | yes | '' |  |
| `ResolvedProvider` | TEXT |  | yes | '' |  |
| `CompiledPrompt` | TEXT |  | yes | '' |  |
| `Similarity` | REAL |  |  |  |  |
| `PromptLayerJson` | TEXT |  | yes | '[]' |  |
| `RequestLayerJson` | TEXT |  | yes | '[]' |  |
| `RequestSnapshotJson` | TEXT |  | yes | '{}' |  |
| `RenderFromPath` | INTEGER |  | yes |  |  |
| `Seed` | INTEGER |  |  |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `ImageId` | TEXT |  |  |  |  |
| `ImagePath` | TEXT |  |  |  |  |
| `GateResultsJson` | TEXT |  | yes | '[]' |  |
| `TimingMs` | INTEGER |  |  |  |  |
| `CostUsd` | TEXT |  |  |  |  |
| `VisualVerdict` | INTEGER |  | yes |  |  |
| `VisualNote` | TEXT |  | yes | '' |  |
| `FailureMessage` | TEXT |  | yes | '' |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ImageRunCells_RunOrdinal` (unique): `RunId`, `Ordinal`

```sql
CREATE TABLE ImageRunCells (
    Id TEXT NOT NULL PRIMARY KEY,
    RunId TEXT NOT NULL,
    SuiteId TEXT NOT NULL,
    CellId TEXT NOT NULL,
    Ordinal INTEGER NOT NULL,
    Name TEXT NOT NULL DEFAULT '',
    CheckpointProfileId TEXT NULL,
    UserDirection TEXT NOT NULL DEFAULT '',
    ExpectedPrompt TEXT NOT NULL DEFAULT '',
    BindingsJson TEXT NOT NULL DEFAULT '[]',
    SeedJson TEXT NOT NULL DEFAULT '{}',
    SettingsJson TEXT NOT NULL DEFAULT '{}',
    GatesJson TEXT NOT NULL DEFAULT '[]',
    CompilerLlmJson TEXT NOT NULL DEFAULT '{}',
    SimilarityTolerance REAL NULL,
    ResolvedCheckpoint TEXT NOT NULL DEFAULT '',
    ResolvedProvider TEXT NOT NULL DEFAULT '',
    CompiledPrompt TEXT NOT NULL DEFAULT '',
    Similarity REAL NULL,
    PromptLayerJson TEXT NOT NULL DEFAULT '[]',
    RequestLayerJson TEXT NOT NULL DEFAULT '[]',
    RequestSnapshotJson TEXT NOT NULL DEFAULT '{}',
    RenderFromPath INTEGER NOT NULL,
    Seed INTEGER NULL,
    Status INTEGER NOT NULL,
    ImageId TEXT NULL,
    ImagePath TEXT NULL,
    GateResultsJson TEXT NOT NULL DEFAULT '[]',
    TimingMs INTEGER NULL,
    CostUsd TEXT NULL,
    VisualVerdict INTEGER NOT NULL,
    VisualNote TEXT NOT NULL DEFAULT '',
    FailureMessage TEXT NOT NULL DEFAULT '',
    UpdatedUtc TEXT NOT NULL
)
```

### `ImageRuns`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `SuiteId` | TEXT |  | yes |  |  |
| `SuiteVersion` | INTEGER |  | yes |  |  |
| `Kind` | INTEGER |  | yes |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `ImageLayerRequested` | INTEGER |  | yes | 0 |  |
| `CompilerLlmJson` | TEXT |  | yes | '{}' |  |
| `Notes` | TEXT |  | yes | '' |  |
| `Provenance` | TEXT |  | yes | '' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ImageRuns_SuiteId`: `SuiteId`, `CreatedUtc`

```sql
CREATE TABLE ImageRuns (
    Id TEXT NOT NULL PRIMARY KEY,
    SuiteId TEXT NOT NULL,
    SuiteVersion INTEGER NOT NULL,
    Kind INTEGER NOT NULL,
    Status INTEGER NOT NULL,
    ImageLayerRequested INTEGER NOT NULL DEFAULT 0,
    CompilerLlmJson TEXT NOT NULL DEFAULT '{}',
    Notes TEXT NOT NULL DEFAULT '',
    Provenance TEXT NOT NULL DEFAULT '',
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ImageStagingProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `DisplayName` | TEXT |  | yes |  |  |
| `Surface` | INTEGER |  | yes |  |  |
| `PlacementLadderJson` | TEXT |  | yes | '[]' |  |
| `ActiveDepth` | INTEGER |  | yes |  |  |
| `ObserverDepth` | INTEGER |  | yes |  |  |
| `DefaultCameraAngle` | TEXT |  | yes | '' |  |
| `DefaultShotSize` | TEXT |  | yes | '' |  |
| `CameraKeywordMapJson` | TEXT |  | yes | '[]' |  |
| `Version` | INTEGER |  | yes | 1 |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `OmniscientShotSize` | TEXT |  | yes | '' |  |
| `DefaultCameraHeight` | TEXT |  | yes | '' |  |

Indexes:
- `IX_ImageStagingProfiles_Surface` (unique): `Surface`

```sql
CREATE TABLE ImageStagingProfiles (
    Id TEXT PRIMARY KEY,
    DisplayName TEXT NOT NULL,
    Surface INTEGER NOT NULL,
    PlacementLadderJson TEXT NOT NULL DEFAULT '[]',
    ActiveDepth INTEGER NOT NULL,
    ObserverDepth INTEGER NOT NULL,
    DefaultCameraAngle TEXT NOT NULL DEFAULT '',
    DefaultShotSize TEXT NOT NULL DEFAULT '',
    CameraKeywordMapJson TEXT NOT NULL DEFAULT '[]',
    Version INTEGER NOT NULL DEFAULT 1,
    UpdatedUtc TEXT NOT NULL
, OmniscientShotSize TEXT NOT NULL DEFAULT '', DefaultCameraHeight TEXT NOT NULL DEFAULT '')
```

### `ImageSuiteCells`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SuiteId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `CheckpointProfileId` | TEXT |  |  |  |  |
| `UserDirection` | TEXT |  | yes | '' |  |
| `ExpectedPrompt` | TEXT |  | yes | '' |  |
| `BindingsJson` | TEXT |  | yes | '[]' |  |
| `SeedJson` | TEXT |  | yes | '{}' |  |
| `SettingsJson` | TEXT |  | yes | '{}' |  |
| `CompilerLlmJson` | TEXT |  | yes | '{}' |  |
| `GatesJson` | TEXT |  | yes | '[]' |  |
| `SimilarityTolerance` | REAL |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `VariantsJson` | TEXT |  | yes | '{}' |  |
| `ProblemsJson` | TEXT |  | yes | '[]' |  |

Indexes:
- `IX_ImageSuiteCells_Suite`: `SuiteId`
- `IX_ImageSuiteCells_SuiteOrdinal` (unique): `SuiteId`, `Ordinal`

```sql
CREATE TABLE ImageSuiteCells (
    Id TEXT PRIMARY KEY,
    SuiteId TEXT NOT NULL,
    Ordinal INTEGER NOT NULL,
    Name TEXT NOT NULL,
    CheckpointProfileId TEXT NULL,
    UserDirection TEXT NOT NULL DEFAULT '',
    ExpectedPrompt TEXT NOT NULL DEFAULT '',
    BindingsJson TEXT NOT NULL DEFAULT '[]',
    SeedJson TEXT NOT NULL DEFAULT '{}',
    SettingsJson TEXT NOT NULL DEFAULT '{}',
    CompilerLlmJson TEXT NOT NULL DEFAULT '{}',
    GatesJson TEXT NOT NULL DEFAULT '[]',
    SimilarityTolerance REAL NULL,
    UpdatedUtc TEXT NOT NULL
, VariantsJson TEXT NOT NULL DEFAULT '{}', ProblemsJson TEXT NOT NULL DEFAULT '[]')
```

### `ImageSuites`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Kind` | INTEGER |  | yes |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `Provenance` | TEXT |  | yes | '' |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ImageSuites_NameVersion` (unique): `Name`, `Version`

```sql
CREATE TABLE ImageSuites (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Version INTEGER NOT NULL,
    Kind INTEGER NOT NULL,
    Status INTEGER NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Provenance TEXT NOT NULL DEFAULT '',
    UpdatedUtc TEXT NOT NULL
)
```

### `ImageWorkflowPromptTemplates`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Key` | TEXT |  | yes |  |  |
| `Scope` | INTEGER |  | yes |  |  |
| `CharacterProfileId` | TEXT |  |  |  |  |
| `WorkflowStep` | TEXT |  | yes | '' |  |
| `Body` | TEXT |  | yes | '' |  |
| `SeedBody` | TEXT |  | yes | '' |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ImageWorkflowPromptTemplates_KeyScope`: `Key`, `Scope`, `CharacterProfileId`

```sql
CREATE TABLE ImageWorkflowPromptTemplates (
    Id TEXT PRIMARY KEY,
    Key TEXT NOT NULL,
    Scope INTEGER NOT NULL,
    CharacterProfileId TEXT NULL,
    WorkflowStep TEXT NOT NULL DEFAULT '',
    Body TEXT NOT NULL DEFAULT '',
    SeedBody TEXT NOT NULL DEFAULT '',
    UpdatedUtc TEXT NOT NULL
)
```

### `MediaCapabilityCells`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CapabilityProfileId` | TEXT |  | yes |  |  |
| `ActorCount` | INTEGER |  | yes |  |  |
| `FaceAngleKey` | TEXT |  | yes |  |  |
| `CropKey` | TEXT |  | yes |  |  |
| `PoseClassKey` | TEXT |  | yes |  |  |
| `CompositionClassKey` | TEXT |  | yes |  |  |
| `ReferenceControlTupleJson` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `EvidenceRunId` | TEXT |  | yes |  |  |
| `FailureReason` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CapabilityProfileId` → `MediaCapabilityProfiles`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_MediaCapabilityCells_ProfileStatus`: `CapabilityProfileId`, `Status`

```sql
CREATE TABLE MediaCapabilityCells (
    Id TEXT PRIMARY KEY, CapabilityProfileId TEXT NOT NULL, ActorCount INTEGER NOT NULL CHECK (ActorCount > 0),
    FaceAngleKey TEXT NOT NULL, CropKey TEXT NOT NULL, PoseClassKey TEXT NOT NULL,
    CompositionClassKey TEXT NOT NULL, ReferenceControlTupleJson TEXT NOT NULL,
    Status TEXT NOT NULL, EvidenceRunId TEXT NOT NULL, FailureReason TEXT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (CapabilityProfileId) REFERENCES MediaCapabilityProfiles(Id) ON DELETE RESTRICT,
    UNIQUE (CapabilityProfileId, ActorCount, FaceAngleKey, CropKey, PoseClassKey, CompositionClassKey, ReferenceControlTupleJson)
)
```

### `MediaCapabilityProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ProviderKey` | TEXT |  | yes |  |  |
| `ModelId` | TEXT |  | yes |  |  |
| `ModelVersion` | TEXT |  | yes |  |  |
| `Operation` | TEXT |  | yes |  |  |
| `CompilerId` | TEXT |  | yes |  |  |
| `CompilerVersion` | TEXT |  | yes |  |  |
| `WorkflowRevision` | TEXT |  | yes |  |  |
| `ContentPolicyKey` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Enabled` | INTEGER |  | yes |  |  |
| `EvidenceRunId` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_MediaCapabilityProfiles_Compiler`: `CompilerId`, `CompilerVersion`, `Status`, `Enabled`

```sql
CREATE TABLE MediaCapabilityProfiles (
    Id TEXT PRIMARY KEY, ProviderKey TEXT NOT NULL, ModelId TEXT NOT NULL,
    ModelVersion TEXT NOT NULL, Operation TEXT NOT NULL, CompilerId TEXT NOT NULL,
    CompilerVersion TEXT NOT NULL, WorkflowRevision TEXT NOT NULL,
    ContentPolicyKey TEXT NOT NULL, Status TEXT NOT NULL, Enabled INTEGER NOT NULL,
    EvidenceRunId TEXT NOT NULL, PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    UNIQUE (ProviderKey, ModelId, ModelVersion, Operation, CompilerId, CompilerVersion, WorkflowRevision)
)
```

### `MediaEditCompilationAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `EditSessionId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `RawIntent` | TEXT |  | yes |  |  |
| `ClarificationContextJson` | TEXT |  |  |  |  |
| `SourceImageSha256` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ResolvedModelSnapshotJson` | TEXT |  | yes |  |  |
| `CompilerSchemaVersion` | TEXT |  | yes |  |  |
| `SystemPromptVersion` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ParsedResultJson` | TEXT |  |  |  |  |
| `Error` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `RegionJson` | TEXT |  |  |  |  |
| `OutpaintJson` | TEXT |  |  |  |  |

Foreign keys:
- `EditSessionId` → `MediaEditSessions`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_MediaEditCompilationAttempts_SessionStatus`: `EditSessionId`, `Status`, `Ordinal`

```sql
CREATE TABLE MediaEditCompilationAttempts (
    Id TEXT PRIMARY KEY, EditSessionId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    RawIntent TEXT NOT NULL, ClarificationContextJson TEXT NULL, SourceImageSha256 TEXT NOT NULL,
    Status TEXT NOT NULL, ResolvedModelSnapshotJson TEXT NOT NULL, CompilerSchemaVersion TEXT NOT NULL,
    SystemPromptVersion TEXT NOT NULL, RawModelResponse TEXT NULL, ParsedResultJson TEXT NULL,
    Error TEXT NULL, CreatedUtc TEXT NOT NULL, StartedUtc TEXT NULL, CompletedUtc TEXT NULL, RegionJson TEXT NULL, OutpaintJson TEXT NULL,
    FOREIGN KEY (EditSessionId) REFERENCES MediaEditSessions(Id) ON DELETE RESTRICT,
    UNIQUE (EditSessionId, Ordinal)
)
```

### `MediaEditPromptRevisions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CompilationAttemptId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `Prompt` | TEXT |  | yes |  |  |
| `RevisionKind` | TEXT |  | yes |  |  |
| `PromptSha256` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CompilationAttemptId` → `MediaEditCompilationAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_MediaEditPromptRevisions_Attempt`: `CompilationAttemptId`, `Ordinal`

```sql
CREATE TABLE MediaEditPromptRevisions (
    Id TEXT PRIMARY KEY, CompilationAttemptId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    Prompt TEXT NOT NULL, RevisionKind TEXT NOT NULL, PromptSha256 TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (CompilationAttemptId) REFERENCES MediaEditCompilationAttempts(Id) ON DELETE RESTRICT,
    UNIQUE (CompilationAttemptId, Ordinal), UNIQUE (CompilationAttemptId, PromptSha256)
)
```

### `MediaEditSessions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SubjectKind` | TEXT |  | yes |  |  |
| `SubjectId` | TEXT |  | yes |  |  |
| `SubjectScopeId` | TEXT |  |  |  |  |
| `SourceImageId` | TEXT |  | yes |  |  |
| `SourceImageSha256` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `DescriptionText` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |

Indexes:
- `IX_MediaEditSessions_Source`: `SourceImageId`, `UpdatedUtc`
- `IX_MediaEditSessions_Subject`: `SubjectKind`, `SubjectId`, `UpdatedUtc`

```sql
CREATE TABLE MediaEditSessions (
    Id TEXT PRIMARY KEY, SubjectKind TEXT NOT NULL, SubjectId TEXT NOT NULL, SubjectScopeId TEXT NULL,
    SourceImageId TEXT NOT NULL, SourceImageSha256 TEXT NOT NULL, Status TEXT NOT NULL,
    DescriptionText TEXT NULL, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL, CompletedUtc TEXT NULL
)
```

### `MediaEditStoreMigration`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Key` | TEXT | 1 |  |  |  |
| `AppliedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE MediaEditStoreMigration (
    Key TEXT PRIMARY KEY, AppliedUtc TEXT NOT NULL
)
```

### `NarrativeGateProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |
| `RulesJson` | TEXT |  | yes | '[]' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE NarrativeGateProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    IsDefault INTEGER NOT NULL DEFAULT 0,
    RulesJson TEXT NOT NULL DEFAULT '[]',
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `OrderedMediaReferenceBindings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CompiledRequestId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `SemanticRole` | TEXT |  | yes |  |  |
| `ActorKey` | TEXT |  |  |  |  |
| `SceneAssetId` | TEXT |  | yes |  |  |
| `SceneAssetVersion` | INTEGER |  | yes |  |  |
| `SceneAssetSha256` | TEXT |  | yes |  |  |
| `IdentityVersionId` | TEXT |  |  |  |  |
| `BodyProfileVersionId` | TEXT |  |  |  |  |
| `WardrobeLookVersionId` | TEXT |  |  |  |  |
| `RegionAssetId` | TEXT |  |  |  |  |
| `BindingSnapshotJson` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `WardrobeLookVersionId` → `CharacterWardrobeLookVersions`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `BodyProfileVersionId` → `CharacterBodyProfileVersions`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `SceneAssetId` → `SceneAssets`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CompiledRequestId` → `CompiledMediaRequests`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_OrderedMediaReferenceBindings_Asset`: `SceneAssetId`

```sql
CREATE TABLE OrderedMediaReferenceBindings (
    Id TEXT PRIMARY KEY, CompiledRequestId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    SemanticRole TEXT NOT NULL, ActorKey TEXT NULL, SceneAssetId TEXT NOT NULL,
    SceneAssetVersion INTEGER NOT NULL CHECK (SceneAssetVersion > 0), SceneAssetSha256 TEXT NOT NULL,
    IdentityVersionId TEXT NULL, BodyProfileVersionId TEXT NULL, WardrobeLookVersionId TEXT NULL,
    RegionAssetId TEXT NULL, BindingSnapshotJson TEXT NOT NULL, PayloadJson TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (CompiledRequestId) REFERENCES CompiledMediaRequests(Id) ON DELETE RESTRICT,
    FOREIGN KEY (SceneAssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT,
    FOREIGN KEY (BodyProfileVersionId) REFERENCES CharacterBodyProfileVersions(Id) ON DELETE RESTRICT,
    FOREIGN KEY (WardrobeLookVersionId) REFERENCES CharacterWardrobeLookVersions(Id) ON DELETE RESTRICT,
    UNIQUE (CompiledRequestId, Ordinal)
)
```

### `ParsedStories`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SourceUrl` | TEXT |  | yes |  |  |
| `SourceDomain` | TEXT |  | yes |  |  |
| `Title` | TEXT |  |  |  |  |
| `ParsedUtc` | TEXT |  | yes |  |  |
| `PageCount` | INTEGER |  | yes |  |  |
| `CombinedText` | TEXT |  | yes |  |  |
| `StructuredPayloadJson` | TEXT |  | yes |  |  |
| `ParseStatus` | TEXT |  | yes |  |  |
| `DiagnosticsSummaryJson` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `Author` | TEXT |  |  |  |  |
| `IsArchived` | INTEGER |  | yes | 0 |  |

Indexes:
- `IX_ParsedStories_SourceUrl`: `SourceUrl`
- `IX_ParsedStories_Author`: `Author`
- `IX_ParsedStories_Title`: `Title`
- `IX_ParsedStories_SourceDomain`: `SourceDomain`
- `IX_ParsedStories_ParsedUtc`: `ParsedUtc`

```sql
CREATE TABLE ParsedStories (
    Id TEXT PRIMARY KEY,
    SourceUrl TEXT NOT NULL,
    SourceDomain TEXT NOT NULL,
    Title TEXT NULL,
    ParsedUtc TEXT NOT NULL,
    PageCount INTEGER NOT NULL,
    CombinedText TEXT NOT NULL,
    StructuredPayloadJson TEXT NOT NULL,
    ParseStatus TEXT NOT NULL,
    DiagnosticsSummaryJson TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, Author TEXT NULL, IsArchived INTEGER NOT NULL DEFAULT 0)
```

### `PhaseRuleOfThumb`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `Phase` | TEXT |  | yes |  |  |
| `RuleOfThumbText` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE PhaseRuleOfThumb (
    Id TEXT NOT NULL PRIMARY KEY,
    Phase TEXT NOT NULL,
    RuleOfThumbText TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE(Phase)
)
```

### `PoseLibraries`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `IsSystem` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE PoseLibraries (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    IsSystem INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL
)
```

### `PosePresets`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Category` | TEXT |  | yes | '' |  |
| `LibraryId` | TEXT |  | yes | '' |  |
| `Keywords` | TEXT |  | yes | '' |  |
| `KeypointsJson` | TEXT |  | yes | '[]' |  |
| `SkeletonPngPath` | TEXT |  |  |  |  |
| `ThumbnailPath` | TEXT |  |  |  |  |
| `KnownGood` | INTEGER |  | yes | 0 |  |
| `ProvenanceJson` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `Stance` | TEXT |  | yes | '' |  |
| `Direction` | TEXT |  | yes | '' |  |
| `CameraAngle` | TEXT |  | yes | '' |  |
| `ContentRating` | TEXT |  | yes | '' |  |
| `MetadataPrompt` | TEXT |  | yes | '' |  |
| `MetadataNeedsReview` | INTEGER |  | yes | 0 |  |
| `MetadataReviewNote` | TEXT |  | yes | '' |  |
| `MetadataOperatorEdited` | INTEGER |  | yes | 0 |  |
| `ApprovedForUse` | INTEGER |  | yes | 0 |  |
| `FaceAngle` | TEXT |  | yes | '' |  |

Indexes:
- `IX_PosePresets_Library`: `LibraryId`, `Category`, `Name`
- `IX_PosePresets_Category`: `Category`, `Name`

```sql
CREATE TABLE PosePresets (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Category TEXT NOT NULL DEFAULT '',
    LibraryId TEXT NOT NULL DEFAULT '',
    Keywords TEXT NOT NULL DEFAULT '',
    KeypointsJson TEXT NOT NULL DEFAULT '[]',
    SkeletonPngPath TEXT NULL,
    ThumbnailPath TEXT NULL,
    KnownGood INTEGER NOT NULL DEFAULT 0,
    ProvenanceJson TEXT NULL,
    CreatedUtc TEXT NOT NULL
, Stance TEXT NOT NULL DEFAULT '', Direction TEXT NOT NULL DEFAULT '', CameraAngle TEXT NOT NULL DEFAULT '', ContentRating TEXT NOT NULL DEFAULT '', MetadataPrompt TEXT NOT NULL DEFAULT '', MetadataNeedsReview INTEGER NOT NULL DEFAULT 0, MetadataReviewNote TEXT NOT NULL DEFAULT '', MetadataOperatorEdited INTEGER NOT NULL DEFAULT 0, ApprovedForUse INTEGER NOT NULL DEFAULT 0, FaceAngle TEXT NOT NULL DEFAULT '')
```

### `ProducedImages`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `SessionId` | TEXT |  |  |  |  |
| `InteractionId` | TEXT |  |  |  |  |
| `BatchId` | TEXT |  |  |  |  |
| `TargetRef` | TEXT |  |  |  |  |
| `ReferenceKind` | TEXT |  |  |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ParentImageId` | TEXT |  |  |  |  |
| `VisionSource` | TEXT |  | yes |  |  |
| `VisionText` | TEXT |  |  |  |  |
| `PromptCompiled` | TEXT |  |  |  |  |
| `PromptEdited` | TEXT |  |  |  |  |
| `NegativePrompt` | TEXT |  |  |  |  |
| `Seed` | INTEGER |  |  |  |  |
| `ModelId` | TEXT |  |  |  |  |
| `EndpointId` | TEXT |  |  |  |  |
| `AppliedReferencesJson` | TEXT |  |  |  |  |
| `IdentityStrategy` | TEXT |  |  |  |  |
| `CostJson` | TEXT |  |  |  |  |
| `StoragePath` | TEXT |  |  |  |  |
| `RefusalMode` | TEXT |  | yes |  |  |
| `ScoreJson` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `CandidateNotes` | TEXT |  |  |  |  |

Indexes:
- `IX_ProducedImages_Status`: `Status`
- `IX_ProducedImages_Parent`: `ParentImageId`
- `IX_ProducedImages_Batch`: `BatchId`
- `IX_ProducedImages_SessionInteraction`: `SessionId`, `InteractionId`

```sql
CREATE TABLE ProducedImages (
    Id TEXT PRIMARY KEY,
    Kind TEXT NOT NULL,
    SessionId TEXT NULL,
    InteractionId TEXT NULL,
    BatchId TEXT NULL,
    TargetRef TEXT NULL,
    ReferenceKind TEXT NULL,
    Status TEXT NOT NULL,
    ParentImageId TEXT NULL,
    VisionSource TEXT NOT NULL,
    VisionText TEXT NULL,
    PromptCompiled TEXT NULL,
    PromptEdited TEXT NULL,
    NegativePrompt TEXT NULL,
    Seed INTEGER NULL,
    ModelId TEXT NULL,
    EndpointId TEXT NULL,
    AppliedReferencesJson TEXT NULL,
    IdentityStrategy TEXT NULL,
    CostJson TEXT NULL,
    StoragePath TEXT NULL,
    RefusalMode TEXT NOT NULL,
    ScoreJson TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    CandidateNotes TEXT NULL
)
```

### `ProductionAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `WorkloadItemId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ConcurrencyVersion` | INTEGER |  | yes |  |  |
| `CompiledRequestId` | TEXT |  | yes |  |  |
| `CompiledRequestHash` | TEXT |  | yes |  |  |
| `ParentAttemptId` | TEXT |  |  |  |  |
| `RepairSourceAttemptId` | TEXT |  |  |  |  |
| `ProviderKey` | TEXT |  |  |  |  |
| `ProviderRequestId` | TEXT |  |  |  |  |
| `ProviderStatusUrl` | TEXT |  |  |  |  |
| `ProviderResponseSnapshotJson` | TEXT |  |  |  |  |
| `OutputFileRelativePath` | TEXT |  |  |  |  |
| `OutputSha256` | TEXT |  |  |  |  |
| `OutputByteLength` | INTEGER |  |  |  |  |
| `OutputMetadataJson` | TEXT |  |  |  |  |
| `CostSnapshotJson` | TEXT |  |  |  |  |
| `FailureCode` | TEXT |  |  |  |  |
| `FailureDiagnostic` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `SubmittedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |

Foreign keys:
- `ParentAttemptId` → `ProductionAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CompiledRequestId` → `CompiledMediaRequests`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `WorkloadItemId` → `ProductionWorkloadItems`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_ProductionAttempts_Provider`: `ProviderKey`, `ProviderRequestId`
- `IX_ProductionAttempts_ItemStatus`: `WorkloadItemId`, `Status`, `AttemptNumber`

```sql
CREATE TABLE ProductionAttempts (
    Id TEXT PRIMARY KEY, WorkloadItemId TEXT NOT NULL, AttemptNumber INTEGER NOT NULL CHECK (AttemptNumber > 0),
    Kind TEXT NOT NULL, Status TEXT NOT NULL, ConcurrencyVersion INTEGER NOT NULL CHECK (ConcurrencyVersion > 0),
    CompiledRequestId TEXT NOT NULL, CompiledRequestHash TEXT NOT NULL,
    ParentAttemptId TEXT NULL, RepairSourceAttemptId TEXT NULL,
    ProviderKey TEXT NULL, ProviderRequestId TEXT NULL, ProviderStatusUrl TEXT NULL,
    ProviderResponseSnapshotJson TEXT NULL, OutputFileRelativePath TEXT NULL, OutputSha256 TEXT NULL,
    OutputByteLength INTEGER NULL, OutputMetadataJson TEXT NULL, CostSnapshotJson TEXT NULL,
    FailureCode TEXT NULL, FailureDiagnostic TEXT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL, SubmittedUtc TEXT NULL, CompletedUtc TEXT NULL,
    FOREIGN KEY (WorkloadItemId) REFERENCES ProductionWorkloadItems(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CompiledRequestId) REFERENCES CompiledMediaRequests(Id) ON DELETE RESTRICT,
    FOREIGN KEY (ParentAttemptId) REFERENCES ProductionAttempts(Id) ON DELETE RESTRICT,
    UNIQUE (WorkloadItemId, AttemptNumber), UNIQUE (ProviderKey, ProviderRequestId)
)
```

### `ProductionDerivatives`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `WorkloadItemId` | TEXT |  | yes |  |  |
| `AttemptId` | TEXT |  | yes |  |  |
| `ReviewDecisionId` | TEXT |  | yes |  |  |
| `SceneAssetId` | TEXT |  | yes |  |  |
| `CapabilityProfileId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `UseScopeKey` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `ApprovedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CapabilityProfileId` → `MediaCapabilityProfiles`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `SceneAssetId` → `SceneAssets`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `ReviewDecisionId` → `ProductionReviewDecisions`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `AttemptId` → `ProductionAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `WorkloadItemId` → `ProductionWorkloadItems`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_ProductionDerivatives_Asset`: `SceneAssetId`, `Status`

```sql
CREATE TABLE ProductionDerivatives (
    Id TEXT PRIMARY KEY, WorkloadItemId TEXT NOT NULL, AttemptId TEXT NOT NULL UNIQUE,
    ReviewDecisionId TEXT NOT NULL UNIQUE, SceneAssetId TEXT NOT NULL,
    CapabilityProfileId TEXT NOT NULL, Status TEXT NOT NULL, UseScopeKey TEXT NOT NULL,
    PayloadJson TEXT NOT NULL, ApprovedUtc TEXT NOT NULL,
    FOREIGN KEY (WorkloadItemId) REFERENCES ProductionWorkloadItems(Id) ON DELETE RESTRICT,
    FOREIGN KEY (AttemptId) REFERENCES ProductionAttempts(Id) ON DELETE RESTRICT,
    FOREIGN KEY (ReviewDecisionId) REFERENCES ProductionReviewDecisions(Id) ON DELETE RESTRICT,
    FOREIGN KEY (SceneAssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CapabilityProfileId) REFERENCES MediaCapabilityProfiles(Id) ON DELETE RESTRICT
)
```

### `ProductionIntentSnapshots`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ContextKind` | TEXT |  | yes |  |  |
| `ContextId` | TEXT |  | yes |  |  |
| `ContextSnapshotJson` | TEXT |  | yes |  |  |
| `ProductionGroupId` | TEXT |  |  |  |  |
| `SessionId` | TEXT |  |  |  |  |
| `CatalogueId` | TEXT |  |  |  |  |
| `BeatId` | TEXT |  |  |  |  |
| `BeatProductionPlanId` | TEXT |  |  |  |  |
| `BeatProductionPlanVersion` | INTEGER |  |  |  |  |
| `MomentSetId` | TEXT |  |  |  |  |
| `MomentSetVersion` | INTEGER |  |  |  |  |
| `MomentId` | TEXT |  |  |  |  |
| `MomentEnrichmentId` | TEXT |  |  |  |  |
| `MomentEnrichmentRevision` | INTEGER |  |  |  |  |
| `Pov` | TEXT |  | yes |  |  |
| `Operation` | TEXT |  | yes |  |  |
| `ContentHash` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `ProductionGroupId` → `SceneImageProductionGroups`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_ProductionIntentSnapshots_Lineage`: `SessionId`, `MomentEnrichmentId`, `MomentEnrichmentRevision`, `Pov`
- `IX_ProductionIntentSnapshots_Group`: `ProductionGroupId`, `CreatedUtc`

```sql
CREATE TABLE ProductionIntentSnapshots (
    Id TEXT PRIMARY KEY, ContextKind TEXT NOT NULL, ContextId TEXT NOT NULL,
    ContextSnapshotJson TEXT NOT NULL, ProductionGroupId TEXT NULL, SessionId TEXT NULL,
    CatalogueId TEXT NULL, BeatId TEXT NULL, BeatProductionPlanId TEXT NULL,
    BeatProductionPlanVersion INTEGER NULL CHECK (BeatProductionPlanVersion > 0),
    MomentSetId TEXT NULL, MomentSetVersion INTEGER NULL CHECK (MomentSetVersion > 0),
    MomentId TEXT NULL, MomentEnrichmentId TEXT NULL,
    MomentEnrichmentRevision INTEGER NULL CHECK (MomentEnrichmentRevision > 0),
    Pov TEXT NOT NULL, Operation TEXT NOT NULL, ContentHash TEXT NOT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (ProductionGroupId) REFERENCES SceneImageProductionGroups(Id) ON DELETE RESTRICT
)
```

### `ProductionReviewDecisions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `WorkloadItemId` | TEXT |  | yes |  |  |
| `AttemptId` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Decision` | TEXT |  | yes |  |  |
| `ReasonCode` | TEXT |  | yes |  |  |
| `Notes` | TEXT |  |  |  |  |
| `DecidedBy` | TEXT |  | yes |  |  |
| `DecidedUtc` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |

Foreign keys:
- `AttemptId` → `ProductionAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `WorkloadItemId` → `ProductionWorkloadItems`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_ProductionReviewDecisions_Attempt`: `AttemptId`, `Version`

```sql
CREATE TABLE ProductionReviewDecisions (
    Id TEXT PRIMARY KEY, WorkloadItemId TEXT NOT NULL, AttemptId TEXT NOT NULL,
    Version INTEGER NOT NULL CHECK (Version > 0), Decision TEXT NOT NULL,
    ReasonCode TEXT NOT NULL, Notes TEXT NULL, DecidedBy TEXT NOT NULL,
    DecidedUtc TEXT NOT NULL, PayloadJson TEXT NOT NULL,
    FOREIGN KEY (WorkloadItemId) REFERENCES ProductionWorkloadItems(Id) ON DELETE RESTRICT,
    FOREIGN KEY (AttemptId) REFERENCES ProductionAttempts(Id) ON DELETE RESTRICT,
    UNIQUE (WorkloadItemId, Version)
)
```

### `ProductionWorkloadItems`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `WorkloadId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `IntentSnapshotId` | TEXT |  | yes |  |  |
| `CompiledRequestId` | TEXT |  | yes |  |  |
| `CompatibilityKey` | TEXT |  | yes |  |  |
| `VariationCount` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ConcurrencyVersion` | INTEGER |  | yes |  |  |
| `CurrentAttemptId` | TEXT |  |  |  |  |
| `FailureCode` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CurrentAttemptId` → `ProductionAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `CompiledRequestId` → `CompiledMediaRequests`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `IntentSnapshotId` → `ProductionIntentSnapshots`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `WorkloadId` → `ProductionWorkloads`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_ProductionWorkloadItems_Compatibility`: `CompatibilityKey`, `Status`
- `IX_ProductionWorkloadItems_WorkloadStatus`: `WorkloadId`, `Status`, `Ordinal`

```sql
CREATE TABLE ProductionWorkloadItems (
    Id TEXT PRIMARY KEY, WorkloadId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    IntentSnapshotId TEXT NOT NULL, CompiledRequestId TEXT NOT NULL, CompatibilityKey TEXT NOT NULL,
    VariationCount INTEGER NOT NULL CHECK (VariationCount > 0), Status TEXT NOT NULL,
    ConcurrencyVersion INTEGER NOT NULL CHECK (ConcurrencyVersion > 0), CurrentAttemptId TEXT NULL,
    FailureCode TEXT NULL,
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (WorkloadId) REFERENCES ProductionWorkloads(Id) ON DELETE RESTRICT,
    FOREIGN KEY (IntentSnapshotId) REFERENCES ProductionIntentSnapshots(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CompiledRequestId) REFERENCES CompiledMediaRequests(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CurrentAttemptId) REFERENCES ProductionAttempts(Id) ON DELETE RESTRICT DEFERRABLE INITIALLY DEFERRED,
    UNIQUE (WorkloadId, Ordinal)
)
```

### `ProductionWorkloads`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ContextKind` | TEXT |  | yes |  |  |
| `ContextId` | TEXT |  | yes |  |  |
| `ContextSnapshotJson` | TEXT |  | yes |  |  |
| `SessionId` | TEXT |  |  |  |  |
| `Revision` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ConcurrencyVersion` | INTEGER |  | yes |  |  |
| `Goal` | TEXT |  | yes |  |  |
| `ContentPolicyKey` | TEXT |  | yes |  |  |
| `ItemCount` | INTEGER |  | yes |  |  |
| `OutputCount` | INTEGER |  | yes |  |  |
| `CompatibilityGroupCount` | INTEGER |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ProductionWorkloads_SessionStatus`: `SessionId`, `Status`, `CreatedUtc`

```sql
CREATE TABLE ProductionWorkloads (
    Id TEXT PRIMARY KEY, ContextKind TEXT NOT NULL, ContextId TEXT NOT NULL,
    ContextSnapshotJson TEXT NOT NULL, SessionId TEXT NULL,
    Revision INTEGER NOT NULL CHECK (Revision > 0),
    Status TEXT NOT NULL, ConcurrencyVersion INTEGER NOT NULL CHECK (ConcurrencyVersion > 0),
    Goal TEXT NOT NULL, ContentPolicyKey TEXT NOT NULL, ItemCount INTEGER NOT NULL CHECK (ItemCount > 0),
    OutputCount INTEGER NOT NULL CHECK (OutputCount > 0), CompatibilityGroupCount INTEGER NOT NULL CHECK (CompatibilityGroupCount > 0),
    PayloadJson TEXT NOT NULL, CreatedUtc TEXT NOT NULL, UNIQUE (ContextKind, ContextId, Revision)
)
```

### `PromptTestRuns`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `Comment` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  | yes |  |  |
| `ModelDisplayName` | TEXT |  | yes |  |  |
| `ProviderName` | TEXT |  | yes |  |  |
| `SystemMessage` | TEXT |  |  |  |  |
| `UserPrompt` | TEXT |  | yes |  |  |
| `Temperature` | REAL |  | yes | 0.7 |  |
| `TopP` | REAL |  | yes | 0.9 |  |
| `MaxTokens` | INTEGER |  | yes | 500 |  |
| `ResultText` | TEXT |  |  |  |  |
| `ResultError` | TEXT |  |  |  |  |
| `PromptCharCount` | INTEGER |  | yes | 0 |  |
| `ResultWordCount` | INTEGER |  | yes | 0 |  |
| `ResultCharCount` | INTEGER |  | yes | 0 |  |
| `ElapsedSeconds` | REAL |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE PromptTestRuns (
    Id TEXT PRIMARY KEY NOT NULL,
    Comment TEXT NULL,
    ModelIdentifier TEXT NOT NULL,
    ModelDisplayName TEXT NOT NULL,
    ProviderName TEXT NOT NULL,
    SystemMessage TEXT NULL,
    UserPrompt TEXT NOT NULL,
    Temperature REAL NOT NULL DEFAULT 0.7,
    TopP REAL NOT NULL DEFAULT 0.9,
    MaxTokens INTEGER NOT NULL DEFAULT 500,
    ResultText TEXT NULL,
    ResultError TEXT NULL,
    PromptCharCount INTEGER NOT NULL DEFAULT 0,
    ResultWordCount INTEGER NOT NULL DEFAULT 0,
    ResultCharCount INTEGER NOT NULL DEFAULT 0,
    ElapsedSeconds REAL NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL
)
```

### `Providers`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `ProviderType` | INTEGER |  | yes |  |  |
| `BaseUrl` | TEXT |  | yes |  |  |
| `ChatCompletionsPath` | TEXT |  | yes | '/v1/chat/completions' |  |
| `TimeoutSeconds` | INTEGER |  | yes | 120 |  |
| `ApiKeyEncrypted` | TEXT |  |  |  |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `Notes` | TEXT |  |  |  |  |
| `ImageCapability` | INTEGER |  | yes | 0 |  |
| `ImageGenerationPath` | TEXT |  | yes | '/v1/images/generations' |  |
| `ContentPolicy` | INTEGER |  | yes | 0 |  |
| `ImageProtocol` | INTEGER |  | yes | 0 |  |
| `LifecycleStrategyIdentifier` | TEXT |  |  |  |  |
| `ReadinessPath` | TEXT |  |  |  |  |
| `ReadinessSuccessContractJson` | TEXT |  |  |  |  |
| `TransitionTimeoutSeconds` | INTEGER |  |  |  |  |
| `TransitionMarginSeconds` | INTEGER |  |  |  |  |
| `ShutdownDrainPolicyJson` | TEXT |  |  |  |  |
| `MaximumActiveRequests` | INTEGER |  |  |  |  |
| `QueueCapacity` | INTEGER |  |  |  |  |
| `CredentialReference` | TEXT |  |  |  |  |
| `ServerIdentityPolicyJson` | TEXT |  |  |  |  |
| `AllowedNetworkBoundary` | TEXT |  |  |  |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |

```sql
CREATE TABLE Providers (
    Id TEXT PRIMARY KEY NOT NULL,
    Name TEXT NOT NULL UNIQUE,
    ProviderType INTEGER NOT NULL,
    BaseUrl TEXT NOT NULL,
    ChatCompletionsPath TEXT NOT NULL DEFAULT '/v1/chat/completions',
    TimeoutSeconds INTEGER NOT NULL DEFAULT 120,
    ApiKeyEncrypted TEXT,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, Notes TEXT, ImageCapability INTEGER NOT NULL DEFAULT 0, ImageGenerationPath TEXT NOT NULL DEFAULT '/v1/images/generations', ContentPolicy INTEGER NOT NULL DEFAULT 0, ImageProtocol INTEGER NOT NULL DEFAULT 0, LifecycleStrategyIdentifier TEXT NULL, ReadinessPath TEXT NULL, ReadinessSuccessContractJson TEXT NULL, TransitionTimeoutSeconds INTEGER NULL, TransitionMarginSeconds INTEGER NULL, ShutdownDrainPolicyJson TEXT NULL, MaximumActiveRequests INTEGER NULL, QueueCapacity INTEGER NULL, CredentialReference TEXT NULL, ServerIdentityPolicyJson TEXT NULL, AllowedNetworkBoundary TEXT NULL, IsDefault INTEGER NOT NULL DEFAULT 0)
```

### `RPFinishFacialTypes`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `PhysicalCues` | TEXT |  | yes | '' |  |
| `EligibleDesireBands` | TEXT |  | yes | '' |  |
| `EligibleSelfRespectBands` | TEXT |  | yes | '' |  |
| `EligibleOtherManDominanceBands` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |

Indexes:
- `IX_RPFinishFacialTypes_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPFinishFacialTypes (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    PhysicalCues TEXT NOT NULL DEFAULT '',
    EligibleDesireBands TEXT NOT NULL DEFAULT '',
    EligibleSelfRespectBands TEXT NOT NULL DEFAULT '',
    EligibleOtherManDominanceBands TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, EscalationTier TEXT NOT NULL DEFAULT 'Low')
```

### `RPFinishHisControlLevels`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `ExampleDialogue` | TEXT |  | yes | '' |  |
| `EligibleOtherManDominanceBands` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |

Indexes:
- `IX_RPFinishHisControlLevels_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPFinishHisControlLevels (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    ExampleDialogue TEXT NOT NULL DEFAULT '',
    EligibleOtherManDominanceBands TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, EscalationTier TEXT NOT NULL DEFAULT 'Low')
```

### `RPFinishLocations`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `Category` | TEXT |  | yes | '' |  |
| `EligibleDesireBands` | TEXT |  | yes | '' |  |
| `EligibleSelfRespectBands` | TEXT |  | yes | '' |  |
| `EligibleOtherManDominanceBands` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |

Indexes:
- `IX_RPFinishLocations_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPFinishLocations (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Category TEXT NOT NULL DEFAULT '',
    EligibleDesireBands TEXT NOT NULL DEFAULT '',
    EligibleSelfRespectBands TEXT NOT NULL DEFAULT '',
    EligibleOtherManDominanceBands TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, EscalationTier TEXT NOT NULL DEFAULT 'Low')
```

### `RPFinishReceptivityLevels`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `PhysicalCues` | TEXT |  | yes | '' |  |
| `NarrativeCue` | TEXT |  | yes | '' |  |
| `EligibleDesireBands` | TEXT |  | yes | '' |  |
| `EligibleSelfRespectBands` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |

Indexes:
- `IX_RPFinishReceptivityLevels_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPFinishReceptivityLevels (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    PhysicalCues TEXT NOT NULL DEFAULT '',
    NarrativeCue TEXT NOT NULL DEFAULT '',
    EligibleDesireBands TEXT NOT NULL DEFAULT '',
    EligibleSelfRespectBands TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, EscalationTier TEXT NOT NULL DEFAULT 'Low')
```

### `RPFinishTransitionActions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `TransitionText` | TEXT |  | yes | '' |  |
| `EligibleDesireBands` | TEXT |  | yes | '' |  |
| `EligibleSelfRespectBands` | TEXT |  | yes | '' |  |
| `EligibleOtherManDominanceBands` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |

Indexes:
- `IX_RPFinishTransitionActions_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPFinishTransitionActions (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    TransitionText TEXT NOT NULL DEFAULT '',
    EligibleDesireBands TEXT NOT NULL DEFAULT '',
    EligibleSelfRespectBands TEXT NOT NULL DEFAULT '',
    EligibleOtherManDominanceBands TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, EscalationTier TEXT NOT NULL DEFAULT 'Low')
```

### `RPFinishingMoveMatrixRows`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `DesireBand` | TEXT |  | yes |  |  |
| `SelfRespectBand` | TEXT |  | yes |  |  |
| `OtherManDominanceBand` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |
| `PrimaryLocationsJson` | TEXT |  | yes | '[]' |  |
| `SecondaryLocationsJson` | TEXT |  | yes | '[]' |  |
| `ExcludedLocationsJson` | TEXT |  | yes | '[]' |  |
| `WifeReceptivity` | TEXT |  | yes | '' |  |
| `WifeBehaviorModifier` | TEXT |  | yes | '' |  |
| `OtherManBehaviorModifier` | TEXT |  | yes | '' |  |
| `TransitionInstruction` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RPFinishingMoveMatrixRows_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE "RPFinishingMoveMatrixRows" (
    Id TEXT PRIMARY KEY,
    DesireBand TEXT NOT NULL,
    SelfRespectBand TEXT NOT NULL,
    OtherManDominanceBand TEXT NOT NULL,
    EscalationTier TEXT NOT NULL DEFAULT 'Low',
    PrimaryLocationsJson TEXT NOT NULL DEFAULT '[]',
    SecondaryLocationsJson TEXT NOT NULL DEFAULT '[]',
    ExcludedLocationsJson TEXT NOT NULL DEFAULT '[]',
    WifeReceptivity TEXT NOT NULL DEFAULT '',
    WifeBehaviorModifier TEXT NOT NULL DEFAULT '',
    OtherManBehaviorModifier TEXT NOT NULL DEFAULT '',
    TransitionInstruction TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE (EscalationTier)
)
```

### `RPFinishingMoveMatrixRows_Archived`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT |  | yes |  |  |
| `ProfileId` | TEXT |  | yes |  |  |
| `DesireBand` | TEXT |  | yes |  |  |
| `SelfRespectBand` | TEXT |  | yes |  |  |
| `DominanceBand` | TEXT |  | yes |  |  |
| `PrimaryLocationsJson` | TEXT |  | yes | '[]' |  |
| `SecondaryLocationsJson` | TEXT |  | yes | '[]' |  |
| `ExcludedLocationsJson` | TEXT |  | yes | '[]' |  |
| `WifeBehaviorModifier` | TEXT |  | yes | '' |  |
| `OtherManBehaviorModifier` | TEXT |  | yes | '' |  |
| `TransitionInstruction` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ArchivedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RPFinishingMoveMatrixRows_Archived (
        Id TEXT NOT NULL,
        ProfileId TEXT NOT NULL,
        DesireBand TEXT NOT NULL,
        SelfRespectBand TEXT NOT NULL,
        DominanceBand TEXT NOT NULL,
        PrimaryLocationsJson TEXT NOT NULL DEFAULT '[]',
        SecondaryLocationsJson TEXT NOT NULL DEFAULT '[]',
        ExcludedLocationsJson TEXT NOT NULL DEFAULT '[]',
        WifeBehaviorModifier TEXT NOT NULL DEFAULT '',
        OtherManBehaviorModifier TEXT NOT NULL DEFAULT '',
        TransitionInstruction TEXT NOT NULL DEFAULT '',
        SortOrder INTEGER NOT NULL DEFAULT 0,
        IsEnabled INTEGER NOT NULL DEFAULT 1,
        CreatedUtc TEXT NOT NULL,
        UpdatedUtc TEXT NOT NULL,
        ArchivedUtc TEXT NOT NULL
    )
```

### `RPFinishingMoveMatrixRows_Archived_v2`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT |  | yes |  |  |
| `DesireBand` | TEXT |  | yes |  |  |
| `SelfRespectBand` | TEXT |  | yes |  |  |
| `DominanceBand` | TEXT |  | yes |  |  |
| `PrimaryLocationsJson` | TEXT |  | yes | '[]' |  |
| `SecondaryLocationsJson` | TEXT |  | yes | '[]' |  |
| `ExcludedLocationsJson` | TEXT |  | yes | '[]' |  |
| `WifeReceptivity` | TEXT |  | yes | '' |  |
| `WifeBehaviorModifier` | TEXT |  | yes | '' |  |
| `OtherManBehaviorModifier` | TEXT |  | yes | '' |  |
| `TransitionInstruction` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ArchivedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RPFinishingMoveMatrixRows_Archived_v2 (
    Id TEXT NOT NULL,
    DesireBand TEXT NOT NULL,
    SelfRespectBand TEXT NOT NULL,
    DominanceBand TEXT NOT NULL,
    PrimaryLocationsJson TEXT NOT NULL DEFAULT '[]',
    SecondaryLocationsJson TEXT NOT NULL DEFAULT '[]',
    ExcludedLocationsJson TEXT NOT NULL DEFAULT '[]',
    WifeReceptivity TEXT NOT NULL DEFAULT '',
    WifeBehaviorModifier TEXT NOT NULL DEFAULT '',
    OtherManBehaviorModifier TEXT NOT NULL DEFAULT '',
    TransitionInstruction TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    ArchivedUtc TEXT NOT NULL
)
```

### `RPPositions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `ShortDescription` | TEXT |  | yes | '' |  |
| `DetailedDescription` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `EscalationTier` | TEXT |  | yes | 'Low' |  |

Indexes:
- `IX_RPPositions_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPPositions (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    ShortDescription TEXT NOT NULL DEFAULT '',
    DetailedDescription TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL, EscalationTier TEXT NOT NULL DEFAULT 'Low',
    UNIQUE (Name)
)
```

### `RPSteerPositionMatrixRows`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `DesireBand` | TEXT |  | yes |  |  |
| `SelfRespectBand` | TEXT |  | yes |  |  |
| `WifeDominanceBand` | TEXT |  | yes |  |  |
| `OtherManDominanceBand` | TEXT |  | yes |  |  |
| `PrimaryPositionsJson` | TEXT |  | yes | '[]' |  |
| `SecondaryPositionsJson` | TEXT |  | yes | '[]' |  |
| `ExcludedPositionsJson` | TEXT |  | yes | '[]' |  |
| `WifeBehaviorModifier` | TEXT |  | yes | '' |  |
| `OtherManBehaviorModifier` | TEXT |  | yes | '' |  |
| `TransitionInstruction` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RPSteerPositionMatrixRows_Sort`: `SortOrder`, `Id`

```sql
CREATE TABLE RPSteerPositionMatrixRows (
    Id TEXT PRIMARY KEY,
    DesireBand TEXT NOT NULL,
    SelfRespectBand TEXT NOT NULL,
    WifeDominanceBand TEXT NOT NULL,
    OtherManDominanceBand TEXT NOT NULL,
    PrimaryPositionsJson TEXT NOT NULL DEFAULT '[]',
    SecondaryPositionsJson TEXT NOT NULL DEFAULT '[]',
    ExcludedPositionsJson TEXT NOT NULL DEFAULT '[]',
    WifeBehaviorModifier TEXT NOT NULL DEFAULT '',
    OtherManBehaviorModifier TEXT NOT NULL DEFAULT '',
    TransitionInstruction TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE (DesireBand, SelfRespectBand, WifeDominanceBand, OtherManDominanceBand)
)
```

### `RPSteerPositionMatrixRows_Archived`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT |  | yes |  |  |
| `ProfileId` | TEXT |  | yes |  |  |
| `DesireBand` | TEXT |  | yes |  |  |
| `SelfRespectBand` | TEXT |  | yes |  |  |
| `WifeDominanceBand` | TEXT |  | yes |  |  |
| `OtherManDominanceBand` | TEXT |  | yes |  |  |
| `PrimaryPositionsJson` | TEXT |  | yes | '[]' |  |
| `SecondaryPositionsJson` | TEXT |  | yes | '[]' |  |
| `ExcludedPositionsJson` | TEXT |  | yes | '[]' |  |
| `WifeBehaviorModifier` | TEXT |  | yes | '' |  |
| `OtherManBehaviorModifier` | TEXT |  | yes | '' |  |
| `TransitionInstruction` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ArchivedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RPSteerPositionMatrixRows_Archived (
        Id TEXT NOT NULL,
        ProfileId TEXT NOT NULL,
        DesireBand TEXT NOT NULL,
        SelfRespectBand TEXT NOT NULL,
        WifeDominanceBand TEXT NOT NULL,
        OtherManDominanceBand TEXT NOT NULL,
        PrimaryPositionsJson TEXT NOT NULL DEFAULT '[]',
        SecondaryPositionsJson TEXT NOT NULL DEFAULT '[]',
        ExcludedPositionsJson TEXT NOT NULL DEFAULT '[]',
        WifeBehaviorModifier TEXT NOT NULL DEFAULT '',
        OtherManBehaviorModifier TEXT NOT NULL DEFAULT '',
        TransitionInstruction TEXT NOT NULL DEFAULT '',
        SortOrder INTEGER NOT NULL DEFAULT 0,
        IsEnabled INTEGER NOT NULL DEFAULT 1,
        CreatedUtc TEXT NOT NULL,
        UpdatedUtc TEXT NOT NULL,
        ArchivedUtc TEXT NOT NULL
    )
```

### `RPThemeAIGuidanceNotes`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `Section` | TEXT |  | yes |  |  |
| `Text` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeAIGuidanceNotes_Theme_Sort`: `ThemeId`, `SortOrder`, `Id`

```sql
CREATE TABLE RPThemeAIGuidanceNotes (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    Section TEXT NOT NULL,
    Text TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeFitRuleClauses`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `FitRuleId` | TEXT |  | yes |  |  |
| `StatName` | TEXT |  | yes |  |  |
| `Comparator` | TEXT |  | yes |  |  |
| `Threshold` | REAL |  | yes |  |  |
| `PenaltyWeight` | REAL |  | yes | 1 |  |
| `Description` | TEXT |  | yes | '' |  |

Foreign keys:
- `FitRuleId` → `RPThemeFitRules`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemeFitRuleClauses (
    Id TEXT PRIMARY KEY,
    FitRuleId TEXT NOT NULL,
    StatName TEXT NOT NULL,
    Comparator TEXT NOT NULL,
    Threshold REAL NOT NULL,
    PenaltyWeight REAL NOT NULL DEFAULT 1,
    Description TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (FitRuleId) REFERENCES RPThemeFitRules(Id) ON DELETE CASCADE
)
```

### `RPThemeFitRules`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `RoleName` | TEXT |  | yes |  |  |
| `RoleWeight` | REAL |  | yes | 1 |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemeFitRules (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    RoleName TEXT NOT NULL,
    RoleWeight REAL NOT NULL DEFAULT 1,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeGuidancePoints`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `Phase` | TEXT |  | yes |  |  |
| `PointType` | TEXT |  | yes |  |  |
| `Text` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemeGuidancePoints (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    Phase TEXT NOT NULL,
    PointType TEXT NOT NULL,
    Text TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeImportIssues`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ImportRunId` | TEXT |  | yes |  |  |
| `SourcePath` | TEXT |  | yes |  |  |
| `Severity` | TEXT |  | yes |  |  |
| `Message` | TEXT |  | yes |  |  |

Foreign keys:
- `ImportRunId` → `RPThemeImportRuns`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemeImportIssues (
    Id TEXT PRIMARY KEY,
    ImportRunId TEXT NOT NULL,
    SourcePath TEXT NOT NULL,
    Severity TEXT NOT NULL,
    Message TEXT NOT NULL,
    FOREIGN KEY (ImportRunId) REFERENCES RPThemeImportRuns(Id) ON DELETE CASCADE
)
```

### `RPThemeImportRuns`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `StartedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  | yes |  |  |
| `ImportedCount` | INTEGER |  | yes | 0 |  |
| `WarningCount` | INTEGER |  | yes | 0 |  |
| `ErrorCount` | INTEGER |  | yes | 0 |  |

```sql
CREATE TABLE RPThemeImportRuns (
    Id TEXT PRIMARY KEY,
    StartedUtc TEXT NOT NULL,
    CompletedUtc TEXT NOT NULL,
    ImportedCount INTEGER NOT NULL DEFAULT 0,
    WarningCount INTEGER NOT NULL DEFAULT 0,
    ErrorCount INTEGER NOT NULL DEFAULT 0
)
```

### `RPThemeKeywords`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `GroupName` | TEXT |  | yes | '' |  |
| `Keyword` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeKeywords_Theme_Sort`: `ThemeId`, `SortOrder`, `Id`

```sql
CREATE TABLE RPThemeKeywords (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    GroupName TEXT NOT NULL DEFAULT '',
    Keyword TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeMachineDefinitions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `DefinitionId` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `MachineKey` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `IsActive` | INTEGER |  | yes | 0 |  |
| `IsSeeded` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeMachineDefinitions_Theme_MachineKey_Version`: `ThemeId`, `MachineKey`, `Version`

```sql
CREATE TABLE RPThemeMachineDefinitions (
    DefinitionId TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    MachineKey TEXT NOT NULL,
    Version INTEGER NOT NULL,
    Name TEXT NOT NULL,
    IsActive INTEGER NOT NULL DEFAULT 0,
    IsSeeded INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE,
    UNIQUE (ThemeId, MachineKey, Version)
)
```

### `RPThemeMachineStates`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `StateId` | TEXT | 1 |  |  |  |
| `DefinitionId` | TEXT |  | yes |  |  |
| `StateCode` | TEXT |  | yes |  |  |
| `Label` | TEXT |  | yes |  |  |
| `IsInitial` | INTEGER |  | yes | 0 |  |
| `IsTerminal` | INTEGER |  | yes | 0 |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `DefinitionId` → `RPThemeMachineDefinitions`(`DefinitionId`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeMachineStates_Definition_Sort`: `DefinitionId`, `SortOrder`, `StateId`

```sql
CREATE TABLE RPThemeMachineStates (
    StateId TEXT PRIMARY KEY,
    DefinitionId TEXT NOT NULL,
    StateCode TEXT NOT NULL,
    Label TEXT NOT NULL,
    IsInitial INTEGER NOT NULL DEFAULT 0,
    IsTerminal INTEGER NOT NULL DEFAULT 0,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (DefinitionId) REFERENCES RPThemeMachineDefinitions(DefinitionId) ON DELETE CASCADE,
    UNIQUE (DefinitionId, StateCode)
)
```

### `RPThemeMachineTransitions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `TransitionId` | TEXT | 1 |  |  |  |
| `DefinitionId` | TEXT |  | yes |  |  |
| `FromStateCode` | TEXT |  | yes |  |  |
| `ToStateCode` | TEXT |  | yes |  |  |
| `Priority` | INTEGER |  | yes |  |  |
| `TriggerType` | TEXT |  | yes |  |  |
| `GateConfigJson` | TEXT |  | yes |  |  |
| `BlockReasonCode` | TEXT |  | yes |  |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `DefinitionId` → `RPThemeMachineDefinitions`(`DefinitionId`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeMachineTransitions_Definition_FromState_Priority`: `DefinitionId`, `FromStateCode`, `Priority`

```sql
CREATE TABLE RPThemeMachineTransitions (
    TransitionId TEXT PRIMARY KEY,
    DefinitionId TEXT NOT NULL,
    FromStateCode TEXT NOT NULL,
    ToStateCode TEXT NOT NULL,
    Priority INTEGER NOT NULL,
    TriggerType TEXT NOT NULL,
    GateConfigJson TEXT NOT NULL,
    BlockReasonCode TEXT NOT NULL,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    FOREIGN KEY (DefinitionId) REFERENCES RPThemeMachineDefinitions(DefinitionId) ON DELETE CASCADE,
    UNIQUE (DefinitionId, FromStateCode, Priority)
)
```

### `RPThemeNarrativeGateRules`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes |  |  |
| `FromPhase` | TEXT |  | yes |  |  |
| `ToPhase` | TEXT |  | yes |  |  |
| `MetricKey` | TEXT |  | yes |  |  |
| `Comparator` | TEXT |  | yes |  |  |
| `Threshold` | REAL |  | yes |  |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeNarrativeGateRules_Theme_Sort`: `ThemeId`, `SortOrder`, `Id`

```sql
CREATE TABLE RPThemeNarrativeGateRules (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    SortOrder INTEGER NOT NULL,
    FromPhase TEXT NOT NULL,
    ToPhase TEXT NOT NULL,
    MetricKey TEXT NOT NULL,
    Comparator TEXT NOT NULL,
    Threshold REAL NOT NULL,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemePhaseGuidance`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `Phase` | TEXT |  | yes |  |  |
| `GuidanceText` | TEXT |  | yes |  |  |
| `DirectiveText` | TEXT |  | yes | '' |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemePhaseGuidance (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    Phase TEXT NOT NULL,
    GuidanceText TEXT NOT NULL, DirectiveText TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeProfileThemeAssignments`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ProfileId` | TEXT |  | yes |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `Tier` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `Weight` | REAL |  | yes | 0 |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)
- `ProfileId` → `RPThemeProfiles`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemeProfileThemeAssignments (
    Id TEXT PRIMARY KEY,
    ProfileId TEXT NOT NULL,
    ThemeId TEXT NOT NULL,
    Tier TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    IsEnabled INTEGER NOT NULL DEFAULT 1, Weight REAL NOT NULL DEFAULT 0,
    FOREIGN KEY (ProfileId) REFERENCES RPThemeProfiles(Id) ON DELETE CASCADE,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE,
    UNIQUE (ProfileId, ThemeId)
)
```

### `RPThemeProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ThemeSelectionTurnsPerTheme` | INTEGER |  | yes | 2 |  |

```sql
CREATE TABLE RPThemeProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    IsDefault INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, ThemeSelectionTurnsPerTheme INTEGER NOT NULL DEFAULT 2)
```

### `RPThemeRelationships`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `ParentThemeId` | TEXT | 1 | yes |  |  |
| `ChildThemeId` | TEXT | 2 | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `ChildThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)
- `ParentThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RPThemeRelationships (
    ParentThemeId TEXT NOT NULL,
    ChildThemeId TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (ParentThemeId, ChildThemeId),
    FOREIGN KEY (ParentThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE,
    FOREIGN KEY (ChildThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeSemanticEventMappings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `EventId` | TEXT |  | yes |  |  |
| `Direction` | TEXT |  | yes |  |  |
| `Delta` | REAL |  | yes |  |  |
| `ConfidenceMin` | REAL |  | yes |  |  |
| `ConfidenceMax` | REAL |  | yes |  |  |
| `ReasonCode` | TEXT |  | yes |  |  |
| `AttributionKey` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `Description` | TEXT |  | yes | '' |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeSemanticEventMappings_Event`: `EventId`, `ThemeId`
- `IX_RPThemeSemanticEventMappings_Theme_Sort`: `ThemeId`, `SortOrder`, `Id`

```sql
CREATE TABLE RPThemeSemanticEventMappings (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    EventId TEXT NOT NULL,
    Direction TEXT NOT NULL,
    Delta REAL NOT NULL,
    ConfidenceMin REAL NOT NULL,
    ConfidenceMax REAL NOT NULL,
    ReasonCode TEXT NOT NULL,
    AttributionKey TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0, Description TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeSemanticStatMappings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `EventId` | TEXT |  | yes |  |  |
| `TargetStat` | TEXT |  | yes |  |  |
| `Direction` | TEXT |  | yes |  |  |
| `Delta` | REAL |  | yes |  |  |
| `ConfidenceMin` | REAL |  | yes |  |  |
| `ConfidenceMax` | REAL |  | yes |  |  |
| `ReasonCode` | TEXT |  | yes |  |  |
| `AttributionKey` | TEXT |  | yes | '' |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeSemanticStatMappings_Event`: `EventId`, `ThemeId`, `TargetStat`
- `IX_RPThemeSemanticStatMappings_Theme_Sort`: `ThemeId`, `SortOrder`, `Id`

```sql
CREATE TABLE RPThemeSemanticStatMappings (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    EventId TEXT NOT NULL,
    TargetStat TEXT NOT NULL,
    Direction TEXT NOT NULL,
    Delta REAL NOT NULL,
    ConfidenceMin REAL NOT NULL,
    ConfidenceMax REAL NOT NULL,
    ReasonCode TEXT NOT NULL,
    AttributionKey TEXT NOT NULL DEFAULT '',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeStatAffinities`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `StatName` | TEXT |  | yes |  |  |
| `Value` | INTEGER |  | yes |  |  |
| `Rationale` | TEXT |  | yes | '' |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeStatAffinities_Theme_Stat`: `ThemeId`, `StatName`

```sql
CREATE TABLE RPThemeStatAffinities (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    StatName TEXT NOT NULL,
    Value INTEGER NOT NULL,
    Rationale TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeStatDecayOverrides`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `StatName` | TEXT |  | yes |  |  |
| `DecayScale` | REAL |  | yes | 1.0 |  |
| `Description` | TEXT |  | yes | '' |  |

Foreign keys:
- `ThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeStatDecayOverrides_Theme`: `ThemeId`

```sql
CREATE TABLE RPThemeStatDecayOverrides (
    Id TEXT PRIMARY KEY,
    ThemeId TEXT NOT NULL,
    StatName TEXT NOT NULL,
    DecayScale REAL NOT NULL DEFAULT 1.0,
    Description TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (ThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemeSuccessorLinks`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SourceThemeId` | TEXT | 1 | yes |  |  |
| `SuccessorThemeId` | TEXT | 2 | yes |  |  |
| `ScoreBoost` | REAL |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `SuccessorThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)
- `SourceThemeId` → `RPThemes`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemeSuccessorLinks_Source_Sort`: `SourceThemeId`, `SortOrder`, `SuccessorThemeId`

```sql
CREATE TABLE RPThemeSuccessorLinks (
    SourceThemeId TEXT NOT NULL,
    SuccessorThemeId TEXT NOT NULL,
    ScoreBoost REAL NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (SourceThemeId, SuccessorThemeId),
    FOREIGN KEY (SourceThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE,
    FOREIGN KEY (SuccessorThemeId) REFERENCES RPThemes(Id) ON DELETE CASCADE
)
```

### `RPThemes`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ProfileId` | TEXT |  | yes |  |  |
| `Label` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `Category` | TEXT |  | yes | '' |  |
| `Weight` | INTEGER |  | yes | 1 |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `NarrativeGateProfileId` | TEXT |  |  |  |  |

Foreign keys:
- `ProfileId` → `RPThemeProfiles`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RPThemes_Label`: `Label`
- `IX_RPThemes_ProfileId_Label`: `ProfileId`, `Label`

```sql
CREATE TABLE RPThemes (
    Id TEXT PRIMARY KEY,
    ProfileId TEXT NOT NULL,
    Label TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Category TEXT NOT NULL DEFAULT '',
    Weight INTEGER NOT NULL DEFAULT 1,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL, NarrativeGateProfileId TEXT NULL,
    FOREIGN KEY (ProfileId) REFERENCES RPThemeProfiles(Id) ON DELETE CASCADE
)
```

### `ReferenceBootstrapBatches`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  |  |  |  |
| `TargetAssetType` | TEXT |  |  |  |  |
| `LocationProfileId` | TEXT |  |  |  |  |
| `Description` | TEXT |  | yes |  |  |
| `FrozenTextBlock` | TEXT |  |  |  |  |
| `RequestedCandidateCount` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE ReferenceBootstrapBatches (
    Id TEXT PRIMARY KEY,
    CharacterProfileId TEXT NULL,
    TargetAssetType TEXT NULL,
    LocationProfileId TEXT NULL,
    Description TEXT NOT NULL,
    FrozenTextBlock TEXT NULL,
    RequestedCandidateCount INTEGER NOT NULL,
    Status TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ReferenceBootstrapLocationProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE ReferenceBootstrapLocationProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Status TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ReferenceBootstrapLocationReferences`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ProfileId` | TEXT |  | yes |  |  |
| `OrderedIndex` | INTEGER |  | yes |  |  |
| `AssetId` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ReferenceBootstrapLocationReferences_ProfileId`: `ProfileId`, `OrderedIndex`

```sql
CREATE TABLE ReferenceBootstrapLocationReferences (
    Id TEXT PRIMARY KEY,
    ProfileId TEXT NOT NULL,
    OrderedIndex INTEGER NOT NULL,
    AssetId TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL
)
```

### `ReferenceWorkflowSettings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CharacterProfileId` | TEXT |  |  |  |  |
| `EditorModelId` | TEXT |  |  |  |  |
| `UpscalerModelName` | TEXT |  |  |  |  |
| `EnhanceTargetLongEdge` | INTEGER |  | yes | 1024 |  |
| `EyeGateMaxAbsIrisDyPercent` | REAL |  | yes | 1.5 |  |
| `QualityGateMinSharpness` | INTEGER |  | yes | 250 |  |
| `CropHeadroomPercent` | INTEGER |  | yes | 8 |  |
| `CropTargetAspect` | REAL |  | yes | 1.0 |  |
| `DeriveByMirrorThreeQuarterRight` | INTEGER |  | yes | 1 |  |
| `DeriveByMirrorProfileRight` | INTEGER |  | yes | 1 |  |
| `DeriveByMirrorThreeQuarterLeft` | INTEGER |  | yes | 0 |  |
| `DeriveByMirrorProfileLeft` | INTEGER |  | yes | 0 |  |
| `EyeToolPythonPath` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `FrontModelId` | TEXT |  |  |  |  |
| `AngleYawMinAbsPercent` | REAL |  | yes | 5.0 |  |
| `BodyModelId` | TEXT |  |  |  |  |
| `BodyImageSize` | TEXT |  |  |  |  |
| `LoraCellModelId` | TEXT |  |  |  |  |
| `RegionGrowMaskBy` | INTEGER |  | yes | 8 |  |
| `RegionFeatherPixels` | INTEGER |  | yes | 0 |  |

```sql
CREATE TABLE ReferenceWorkflowSettings (
    Id TEXT PRIMARY KEY,
    CharacterProfileId TEXT NULL,
    EditorModelId TEXT NULL,
    UpscalerModelName TEXT NULL,
    EnhanceTargetLongEdge INTEGER NOT NULL DEFAULT 1024,
    EyeGateMaxAbsIrisDyPercent REAL NOT NULL DEFAULT 1.5,
    QualityGateMinSharpness INTEGER NOT NULL DEFAULT 250,
    CropHeadroomPercent INTEGER NOT NULL DEFAULT 8,
    CropTargetAspect REAL NOT NULL DEFAULT 1.0,
    DeriveByMirrorThreeQuarterRight INTEGER NOT NULL DEFAULT 1,
    DeriveByMirrorProfileRight INTEGER NOT NULL DEFAULT 1,
    DeriveByMirrorThreeQuarterLeft INTEGER NOT NULL DEFAULT 0,
    DeriveByMirrorProfileLeft INTEGER NOT NULL DEFAULT 0,
    EyeToolPythonPath TEXT NULL,
    UpdatedUtc TEXT NOT NULL
, FrontModelId TEXT NULL, AngleYawMinAbsPercent REAL NOT NULL DEFAULT 5.0, BodyModelId TEXT NULL, BodyImageSize TEXT NULL, LoraCellModelId TEXT NULL, RegionGrowMaskBy INTEGER NOT NULL DEFAULT 8, RegionFeatherPixels INTEGER NOT NULL DEFAULT 0)
```

### `RegisteredModels`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `ProviderId` | TEXT |  | yes |  |  |
| `ModelIdentifier` | TEXT |  | yes |  |  |
| `DisplayName` | TEXT |  | yes |  |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `ContextWindowSize` | INTEGER |  | yes | 0 |  |
| `Quantization` | TEXT |  | yes | '' |  |
| `ParameterCount` | TEXT |  | yes | '' |  |
| `Notes` | TEXT |  |  |  |  |
| `SupportsThinkingControl` | INTEGER |  | yes | 0 |  |
| `ModelKind` | INTEGER |  | yes | 0 |  |
| `ImageSizeSupported` | TEXT |  |  |  |  |
| `ImageEditorDiffusionModel` | TEXT |  |  |  |  |
| `ImageEditorTextEncoder` | TEXT |  |  |  |  |
| `ImageEditorVae` | TEXT |  |  |  |  |
| `ImageEditorSteps` | INTEGER |  |  |  |  |
| `ImageEditorCfg` | REAL |  |  |  |  |
| `ImageEditorSampler` | TEXT |  |  |  |  |
| `ImageEditorScheduler` | TEXT |  |  |  |  |
| `ImageEditorDenoise` | REAL |  |  |  |  |
| `ImageEditorAuraFlowShift` | REAL |  |  |  |  |
| `ImageEditorCfgNormStrength` | REAL |  |  |  |  |
| `SupportsImageInput` | INTEGER |  | yes | 0 |  |
| `MaximumInputImages` | INTEGER |  |  |  |  |
| `MaximumInputImageBytes` | INTEGER |  |  |  |  |
| `MaximumInputImagePixels` | INTEGER |  |  |  |  |
| `MaximumInputImageDimension` | INTEGER |  |  |  |  |
| `AcceptedInputMediaTypes` | TEXT |  |  |  |  |
| `MaximumResponseBytes` | INTEGER |  |  |  |  |
| `RuntimeRevision` | TEXT |  |  |  |  |
| `ArtifactRevision` | TEXT |  |  |  |  |
| `IdentityMechanism` | TEXT |  |  |  |  |
| `IdentityStrength` | REAL |  |  |  |  |
| `IdentityAdapterRef` | TEXT |  |  |  |  |
| `IdentityClipVisionRef` | TEXT |  |  |  |  |
| `SceneImageModelFamily` | INTEGER |  | yes | 0 |  |
| `PromptDialect` | INTEGER |  | yes | 0 |  |
| `SupportsStructuredJsonSchema` | INTEGER |  | yes | 0 |  |
| `StructuredOutputMode` | INTEGER |  | yes | 0 |  |
| `MaximumContextTokens` | INTEGER |  |  |  |  |
| `MaximumOutputTokens` | INTEGER |  |  |  |  |
| `SupportedIdentityStrategiesJson` | TEXT |  | yes | '[]' |  |
| `SupportedVisualStrategiesJson` | TEXT |  | yes | '[]' |  |
| `CapabilityQualificationsJson` | TEXT |  | yes | '[]' |  |
| `ImageEditorGraphKind` | TEXT |  |  |  |  |
| `ImageEditorLoraName` | TEXT |  |  |  |  |
| `ImageEditorLoraStrength` | REAL |  |  |  |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |
| `ImageEditorLoraCapability` | TEXT |  |  |  |  |

Foreign keys:
- `ProviderId` → `Providers`(`Id`) (on update NO ACTION, on delete CASCADE)

```sql
CREATE TABLE RegisteredModels (
    Id TEXT PRIMARY KEY NOT NULL,
    ProviderId TEXT NOT NULL,
    ModelIdentifier TEXT NOT NULL,
    DisplayName TEXT NOT NULL,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL, ContextWindowSize INTEGER NOT NULL DEFAULT 0, Quantization TEXT NOT NULL DEFAULT '', ParameterCount TEXT NOT NULL DEFAULT '', Notes TEXT, SupportsThinkingControl INTEGER NOT NULL DEFAULT 0, ModelKind INTEGER NOT NULL DEFAULT 0, ImageSizeSupported TEXT NULL, ImageEditorDiffusionModel TEXT NULL, ImageEditorTextEncoder TEXT NULL, ImageEditorVae TEXT NULL, ImageEditorSteps INTEGER NULL, ImageEditorCfg REAL NULL, ImageEditorSampler TEXT NULL, ImageEditorScheduler TEXT NULL, ImageEditorDenoise REAL NULL, ImageEditorAuraFlowShift REAL NULL, ImageEditorCfgNormStrength REAL NULL, SupportsImageInput INTEGER NOT NULL DEFAULT 0, MaximumInputImages INTEGER NULL, MaximumInputImageBytes INTEGER NULL, MaximumInputImagePixels INTEGER NULL, MaximumInputImageDimension INTEGER NULL, AcceptedInputMediaTypes TEXT NULL, MaximumResponseBytes INTEGER NULL, RuntimeRevision TEXT NULL, ArtifactRevision TEXT NULL, IdentityMechanism TEXT NULL, IdentityStrength REAL NULL, IdentityAdapterRef TEXT NULL, IdentityClipVisionRef TEXT NULL, SceneImageModelFamily INTEGER NOT NULL DEFAULT 0, PromptDialect INTEGER NOT NULL DEFAULT 0, SupportsStructuredJsonSchema INTEGER NOT NULL DEFAULT 0, StructuredOutputMode INTEGER NOT NULL DEFAULT 0, MaximumContextTokens INTEGER NULL, MaximumOutputTokens INTEGER NULL, SupportedIdentityStrategiesJson TEXT NOT NULL DEFAULT '[]', SupportedVisualStrategiesJson TEXT NOT NULL DEFAULT '[]', CapabilityQualificationsJson TEXT NOT NULL DEFAULT '[]', ImageEditorGraphKind TEXT NULL, ImageEditorLoraName TEXT NULL, ImageEditorLoraStrength REAL NULL, IsDefault INTEGER NOT NULL DEFAULT 0, ImageEditorLoraCapability TEXT NULL,
    FOREIGN KEY (ProviderId) REFERENCES Providers(Id) ON DELETE CASCADE,
    UNIQUE (ProviderId, ModelIdentifier)
)
```

### `RoleDefinitions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `UseForAdaptiveProfiles` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RoleDefinitions (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    UseForAdaptiveProfiles INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `RolePlayDebugEvents`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `CorrelationId` | TEXT |  |  |  |  |
| `InteractionId` | TEXT |  |  |  |  |
| `EventKind` | TEXT |  | yes |  |  |
| `Severity` | TEXT |  | yes |  |  |
| `ActorName` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `DurationMs` | INTEGER |  |  |  |  |
| `Summary` | TEXT |  | yes | '' |  |
| `MetadataJson` | TEXT |  | yes | '{}' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayDebugEvents_Kind_CreatedUtc`: `EventKind`, `CreatedUtc`
- `IX_RolePlayDebugEvents_Session_CreatedUtc`: `SessionId`, `CreatedUtc`

```sql
CREATE TABLE RolePlayDebugEvents (
    Id TEXT PRIMARY KEY NOT NULL,
    SessionId TEXT NOT NULL,
    CorrelationId TEXT NULL,
    InteractionId TEXT NULL,
    EventKind TEXT NOT NULL,
    Severity TEXT NOT NULL,
    ActorName TEXT NULL,
    ModelIdentifier TEXT NULL,
    ProviderName TEXT NULL,
    DurationMs INTEGER NULL,
    Summary TEXT NOT NULL DEFAULT '',
    MetadataJson TEXT NOT NULL DEFAULT '{}',
    CreatedUtc TEXT NOT NULL
)
```

### `RolePlaySemanticInteractionAnalysisState`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `InteractionId` | TEXT |  | yes |  |  |
| `CharacterId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `ResultJson` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `AnalyzedUtc` | TEXT |  |  |  |  |
| `PromptSystem` | TEXT |  |  |  |  |
| `PromptUser` | TEXT |  |  |  |  |
| `RawModelOutput` | TEXT |  |  |  |  |

Indexes:
- `IX_RolePlaySemanticAnalysis_Session_UpdatedUtc`: `SessionId`, `UpdatedUtc`

```sql
CREATE TABLE RolePlaySemanticInteractionAnalysisState (
    Id TEXT NOT NULL PRIMARY KEY,
    SessionId TEXT NOT NULL,
    InteractionId TEXT NOT NULL,
    CharacterId TEXT NOT NULL,
    Status TEXT NOT NULL,
    ErrorMessage TEXT NULL,
    ResultJson TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    AnalyzedUtc TEXT NULL, PromptSystem TEXT NULL, PromptUser TEXT NULL, RawModelOutput TEXT NULL,
    UNIQUE (SessionId, InteractionId)
)
```

### `RolePlayStatKeywordCategories`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `StatName` | TEXT |  | yes |  |  |
| `PerKeywordDelta` | INTEGER |  | yes |  |  |
| `MaxAbsDelta` | INTEGER |  | yes |  |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RolePlayStatKeywordCategories (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    StatName TEXT NOT NULL,
    PerKeywordDelta INTEGER NOT NULL,
    MaxAbsDelta INTEGER NOT NULL,
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `RolePlayStatKeywordRules`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CategoryId` | TEXT |  | yes |  |  |
| `Keyword` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |

Foreign keys:
- `CategoryId` → `RolePlayStatKeywordCategories`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_RolePlayStatKeywordRules_Category_Sort`: `CategoryId`, `SortOrder`, `Keyword`

```sql
CREATE TABLE RolePlayStatKeywordRules (
    Id TEXT PRIMARY KEY,
    CategoryId TEXT NOT NULL,
    Keyword TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (CategoryId) REFERENCES RolePlayStatKeywordCategories(Id) ON DELETE CASCADE
)
```

### `RolePlayV2AdaptiveStates`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 |  |  |  |
| `ActiveScenarioId` | TEXT |  |  |  |  |
| `CurrentPhase` | TEXT |  | yes |  |  |
| `TurnCountInPhase` | INTEGER |  | yes |  |  |
| `ConsecutiveLeadCount` | INTEGER |  | yes |  |  |
| `LastEvaluationUtc` | TEXT |  | yes |  |  |
| `CycleIndex` | INTEGER |  | yes |  |  |
| `ActiveFormulaVersion` | TEXT |  | yes |  |  |
| `CharacterSnapshotsJson` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ActiveVariantId` | TEXT |  |  |  |  |
| `SelectedWillingnessProfileId` | TEXT |  |  |  |  |
| `HusbandAwarenessProfileId` | TEXT |  |  |  |  |
| `CurrentSceneLocation` | TEXT |  |  |  |  |
| `CharacterLocationsJson` | TEXT |  | yes | '[]' |  |
| `CharacterLocationPerceptionsJson` | TEXT |  | yes | '[]' |  |
| `SelectedNarrativeGateProfileId` | TEXT |  |  |  |  |
| `PhaseOverrideFloor` | TEXT |  |  |  |  |
| `PhaseOverrideScenarioId` | TEXT |  |  |  |  |
| `PhaseOverrideCycleIndex` | INTEGER |  |  |  |  |
| `PhaseOverrideSource` | TEXT |  |  |  |  |
| `PhaseOverrideAppliedUtc` | TEXT |  |  |  |  |
| `CurrentBeatCode` | TEXT |  |  |  |  |
| `TurnsInCurrentBeat` | INTEGER |  | yes | 0 |  |
| `ThemeMachineSnapshotJson` | TEXT |  |  |  |  |
| `CompletedScenarios` | INTEGER |  | yes | 0 |  |
| `InteractionsSinceCommitment` | INTEGER |  | yes | 0 |  |
| `InteractionsInApproaching` | INTEGER |  | yes | 0 |  |
| `ScenarioCommitmentTimeUtc` | TEXT |  |  |  |  |
| `SemanticStepSucceeded` | INTEGER |  | yes | 1 |  |
| `SemanticDeltaBreakdownsJson` | TEXT |  | yes | '[]' |  |
| `SemanticStatDeltaBreakdownsJson` | TEXT |  | yes | '[]' |  |
| `CharacterEncounterProfileIdsJson` | TEXT |  |  |  |  |
| `SelectedResistanceProfileId` | TEXT |  |  |  |  |
| `CurrentEncounterNumber` | INTEGER |  | yes | 0 |  |
| `InteractionsInCurrentEncounter` | INTEGER |  | yes | 0 |  |
| `TimeSkipPending` | INTEGER |  | yes | 0 |  |
| `CurrentTimeSkipPhase` | INTEGER |  | yes | 0 |  |
| `LastEncounterEvidenceSpan` | TEXT |  |  |  |  |
| `GlobalEncounterCount` | INTEGER |  | yes | 0 |  |
| `CurrentEncounterStartInteractionIndex` | INTEGER |  | yes | 0 |  |
| `IsEncounterActive` | INTEGER |  | yes | 0 |  |
| `TurnsSinceCommitment` | INTEGER |  | yes | 0 |  |
| `TurnsInApproaching` | INTEGER |  | yes | 0 |  |
| `TurnsInCurrentEncounter` | INTEGER |  | yes | 0 |  |
| `CurrentTimeOfDay` | TEXT |  |  |  |  |
| `TimeOfDayManuallySet` | INTEGER |  | yes | 0 |  |
| `WillingnessToCheat` | INTEGER |  | yes | 50 |  |

```sql
CREATE TABLE RolePlayV2AdaptiveStates (
    SessionId TEXT PRIMARY KEY,
    ActiveScenarioId TEXT NULL,
    CurrentPhase TEXT NOT NULL,
    TurnCountInPhase INTEGER NOT NULL,
    ConsecutiveLeadCount INTEGER NOT NULL,
    LastEvaluationUtc TEXT NOT NULL,
    CycleIndex INTEGER NOT NULL,
    ActiveFormulaVersion TEXT NOT NULL,
    CharacterSnapshotsJson TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, ActiveVariantId TEXT NULL, SelectedWillingnessProfileId TEXT NULL, HusbandAwarenessProfileId TEXT NULL, CurrentSceneLocation TEXT NULL, CharacterLocationsJson TEXT NOT NULL DEFAULT '[]', CharacterLocationPerceptionsJson TEXT NOT NULL DEFAULT '[]', SelectedNarrativeGateProfileId TEXT NULL, PhaseOverrideFloor TEXT NULL, PhaseOverrideScenarioId TEXT NULL, PhaseOverrideCycleIndex INTEGER NULL, PhaseOverrideSource TEXT NULL, PhaseOverrideAppliedUtc TEXT NULL, CurrentBeatCode TEXT NULL, TurnsInCurrentBeat INTEGER NOT NULL DEFAULT 0, ThemeMachineSnapshotJson TEXT NULL, CompletedScenarios INTEGER NOT NULL DEFAULT 0, InteractionsSinceCommitment INTEGER NOT NULL DEFAULT 0, InteractionsInApproaching INTEGER NOT NULL DEFAULT 0, ScenarioCommitmentTimeUtc TEXT NULL, SemanticStepSucceeded INTEGER NOT NULL DEFAULT 1, SemanticDeltaBreakdownsJson TEXT NOT NULL DEFAULT '[]', SemanticStatDeltaBreakdownsJson TEXT NOT NULL DEFAULT '[]', CharacterEncounterProfileIdsJson TEXT NULL, SelectedResistanceProfileId TEXT NULL, CurrentEncounterNumber INTEGER NOT NULL DEFAULT 0, InteractionsInCurrentEncounter INTEGER NOT NULL DEFAULT 0, TimeSkipPending INTEGER NOT NULL DEFAULT 0, CurrentTimeSkipPhase INTEGER NOT NULL DEFAULT 0, LastEncounterEvidenceSpan TEXT, GlobalEncounterCount INTEGER NOT NULL DEFAULT 0, CurrentEncounterStartInteractionIndex INTEGER NOT NULL DEFAULT 0, IsEncounterActive INTEGER NOT NULL DEFAULT 0, TurnsSinceCommitment INTEGER NOT NULL DEFAULT 0, TurnsInApproaching INTEGER NOT NULL DEFAULT 0, TurnsInCurrentEncounter INTEGER NOT NULL DEFAULT 0, CurrentTimeOfDay TEXT NULL, TimeOfDayManuallySet INTEGER NOT NULL DEFAULT 0, WillingnessToCheat INTEGER NOT NULL DEFAULT 50)
```

### `RolePlayV2CandidateEvaluations`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `EvaluationId` | TEXT |  | yes |  |  |
| `ScenarioId` | TEXT |  | yes |  |  |
| `StageAWillingnessTier` | TEXT |  | yes |  |  |
| `StageBEligible` | INTEGER |  | yes |  |  |
| `FitScore` | REAL |  | yes |  |  |
| `Confidence` | REAL |  | yes |  |  |
| `TieBreakKey` | TEXT |  | yes |  |  |
| `Rationale` | TEXT |  | yes |  |  |
| `EvaluatedUtc` | TEXT |  | yes |  |  |
| `CharacterAlignmentScore` | REAL |  | yes | 0 |  |
| `NarrativeEvidenceScore` | REAL |  | yes | 0 |  |
| `PreferencePriorityScore` | REAL |  | yes | 0 |  |
| `DetailsJson` | TEXT |  | yes | '{}' |  |
| `UnpenalizedFitScore` | REAL |  | yes | 0 |  |
| `SuccessorCausalityBoost` | REAL |  | yes | 0 |  |

Indexes:
- `IX_RolePlayV2CandidateEvaluations_Session_EvaluatedUtc`: `SessionId`, `EvaluatedUtc`

```sql
CREATE TABLE RolePlayV2CandidateEvaluations (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SessionId TEXT NOT NULL,
    EvaluationId TEXT NOT NULL,
    ScenarioId TEXT NOT NULL,
    StageAWillingnessTier TEXT NOT NULL,
    StageBEligible INTEGER NOT NULL,
    FitScore REAL NOT NULL,
    Confidence REAL NOT NULL,
    TieBreakKey TEXT NOT NULL,
    Rationale TEXT NOT NULL,
    EvaluatedUtc TEXT NOT NULL
, CharacterAlignmentScore REAL NOT NULL DEFAULT 0, NarrativeEvidenceScore REAL NOT NULL DEFAULT 0, PreferencePriorityScore REAL NOT NULL DEFAULT 0, DetailsJson TEXT NOT NULL DEFAULT '{}', UnpenalizedFitScore REAL NOT NULL DEFAULT 0, SuccessorCausalityBoost REAL NOT NULL DEFAULT 0)
```

### `RolePlayV2CompletionMetadata`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `CycleIndex` | INTEGER |  | yes |  |  |
| `ScenarioId` | TEXT |  | yes |  |  |
| `PeakPhase` | TEXT |  | yes |  |  |
| `ResetReason` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RolePlayV2CompletionMetadata (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SessionId TEXT NOT NULL,
    CycleIndex INTEGER NOT NULL,
    ScenarioId TEXT NOT NULL,
    PeakPhase TEXT NOT NULL,
    ResetReason TEXT NOT NULL,
    StartedUtc TEXT NOT NULL,
    CompletedUtc TEXT NOT NULL
)
```

### `RolePlayV2ConceptInjections`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RolePlayV2ConceptInjections (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SessionId TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL
)
```

### `RolePlayV2DecisionOptions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `OptionId` | TEXT | 1 |  |  |  |
| `DecisionPointId` | TEXT |  | yes |  |  |
| `DisplayText` | TEXT |  | yes |  |  |
| `VisibilityMode` | TEXT |  | yes |  |  |
| `Prerequisites` | TEXT |  | yes |  |  |
| `StatDeltaMap` | TEXT |  | yes |  |  |
| `IsCustomResponseFallback` | INTEGER |  | yes |  |  |
| `ResponsePreview` | TEXT |  | yes | '' |  |
| `BehaviorStyleHint` | TEXT |  | yes | '' |  |
| `CharacterDirectionInstruction` | TEXT |  | yes | '' |  |
| `ChatInstruction` | TEXT |  | yes | '' |  |

```sql
CREATE TABLE RolePlayV2DecisionOptions (
    OptionId TEXT PRIMARY KEY,
    DecisionPointId TEXT NOT NULL,
    DisplayText TEXT NOT NULL,
    VisibilityMode TEXT NOT NULL,
    Prerequisites TEXT NOT NULL,
    StatDeltaMap TEXT NOT NULL,
    IsCustomResponseFallback INTEGER NOT NULL
, ResponsePreview TEXT NOT NULL DEFAULT '', BehaviorStyleHint TEXT NOT NULL DEFAULT '', CharacterDirectionInstruction TEXT NOT NULL DEFAULT '', ChatInstruction TEXT NOT NULL DEFAULT '')
```

### `RolePlayV2DecisionPoints`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `DecisionPointId` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `ScenarioId` | TEXT |  | yes |  |  |
| `Phase` | TEXT |  | yes |  |  |
| `TriggerSource` | TEXT |  | yes |  |  |
| `TransparencyMode` | TEXT |  | yes |  |  |
| `OptionIdsJson` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `ContextSummary` | TEXT |  | yes | '' |  |
| `AskingActorName` | TEXT |  | yes | '' |  |
| `TargetActorId` | TEXT |  | yes | '' |  |

Indexes:
- `IX_RolePlayV2DecisionPoints_Session_CreatedUtc`: `SessionId`, `CreatedUtc`

```sql
CREATE TABLE RolePlayV2DecisionPoints (
    DecisionPointId TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    ScenarioId TEXT NOT NULL,
    Phase TEXT NOT NULL,
    TriggerSource TEXT NOT NULL,
    TransparencyMode TEXT NOT NULL,
    OptionIdsJson TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL
, ContextSummary TEXT NOT NULL DEFAULT '', AskingActorName TEXT NOT NULL DEFAULT '', TargetActorId TEXT NOT NULL DEFAULT '')
```

### `RolePlayV2EncounterSummaries`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `CharacterId` | TEXT |  | yes |  |  |
| `SummaryType` | TEXT |  | yes |  |  |
| `CycleIndex` | INTEGER |  | yes | 0 |  |
| `FromPhase` | TEXT |  | yes |  |  |
| `ToPhase` | TEXT |  | yes |  |  |
| `OccurredUtc` | TEXT |  | yes |  |  |
| `TurnCountInPhase` | INTEGER |  | yes | 0 |  |
| `SceneLocation` | TEXT |  |  |  |  |
| `ActiveThemeId` | TEXT |  |  |  |  |
| `FinishingMoveId` | TEXT |  |  |  |  |
| `PositionIdsJson` | TEXT |  |  |  |  |
| `CharacterStatsSnapshotJson` | TEXT |  | yes | '{}' |  |
| `TemplateSummary` | TEXT |  | yes | '' |  |
| `LlmSummary` | TEXT |  |  |  |  |
| `LlmEnhancedUtc` | TEXT |  |  |  |  |
| `EncounterNumber` | INTEGER |  | yes | 0 |  |
| `DetectionEvidence` | TEXT |  |  |  |  |
| `StartInteractionIndex` | INTEGER |  | yes | 0 |  |
| `EndInteractionIndex` | INTEGER |  | yes | 0 |  |
| `EnrichmentPrompt` | TEXT |  |  |  |  |

Indexes:
- `IX_RolePlayV2EncounterSummaries_Session_OccurredUtc`: `SessionId`, `OccurredUtc`

```sql
CREATE TABLE RolePlayV2EncounterSummaries (
    Id                          TEXT NOT NULL PRIMARY KEY,
    SessionId                   TEXT NOT NULL,
    CharacterId                 TEXT NOT NULL,
    SummaryType                 TEXT NOT NULL,
    CycleIndex                  INTEGER NOT NULL DEFAULT 0,
    FromPhase                   TEXT NOT NULL,
    ToPhase                     TEXT NOT NULL,
    OccurredUtc                 TEXT NOT NULL,
    TurnCountInPhase     INTEGER NOT NULL DEFAULT 0,
    SceneLocation               TEXT NULL,
    ActiveThemeId               TEXT NULL,
    FinishingMoveId             TEXT NULL,
    PositionIdsJson             TEXT NULL,
    CharacterStatsSnapshotJson  TEXT NOT NULL DEFAULT '{}',
    TemplateSummary             TEXT NOT NULL DEFAULT '',
    LlmSummary                  TEXT NULL,
    LlmEnhancedUtc              TEXT NULL
, EncounterNumber INTEGER NOT NULL DEFAULT 0, DetectionEvidence TEXT NULL, StartInteractionIndex INTEGER NOT NULL DEFAULT 0, EndInteractionIndex INTEGER NOT NULL DEFAULT 0, EnrichmentPrompt TEXT NULL)
```

### `RolePlayV2FormulaVersionRefs`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `CycleIndex` | INTEGER |  | yes |  |  |
| `FormulaVersionId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `ParameterPayload` | TEXT |  | yes |  |  |
| `EffectiveFromUtc` | TEXT |  | yes |  |  |
| `IsDefault` | INTEGER |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RolePlayV2FormulaVersionRefs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SessionId TEXT NOT NULL,
    CycleIndex INTEGER NOT NULL,
    FormulaVersionId TEXT NOT NULL,
    Name TEXT NOT NULL,
    ParameterPayload TEXT NOT NULL,
    EffectiveFromUtc TEXT NOT NULL,
    IsDefault INTEGER NOT NULL,
    CreatedUtc TEXT NOT NULL
)
```

### `RolePlayV2PairwiseStats`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `SourceCharacterId` | TEXT | 2 | yes |  |  |
| `TargetCharacterId` | TEXT | 3 | yes |  |  |
| `StatsJson` | TEXT |  | yes | '{}' |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RolePlayV2PairwiseStats (
    SessionId TEXT NOT NULL,
    SourceCharacterId TEXT NOT NULL,
    TargetCharacterId TEXT NOT NULL,
    StatsJson TEXT NOT NULL DEFAULT '{}',
    UpdatedUtc TEXT NOT NULL,
    PRIMARY KEY (SessionId, SourceCharacterId, TargetCharacterId)
)
```

### `RolePlayV2PhaseTransitions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `TransitionId` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `FromPhase` | TEXT |  | yes |  |  |
| `ToPhase` | TEXT |  | yes |  |  |
| `TriggerType` | TEXT |  | yes |  |  |
| `EvidencePayload` | TEXT |  | yes |  |  |
| `ReasonCode` | TEXT |  | yes |  |  |
| `OccurredUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayV2PhaseTransitions_Session_OccurredUtc`: `SessionId`, `OccurredUtc`

```sql
CREATE TABLE RolePlayV2PhaseTransitions (
    TransitionId TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    FromPhase TEXT NOT NULL,
    ToPhase TEXT NOT NULL,
    TriggerType TEXT NOT NULL,
    EvidencePayload TEXT NOT NULL,
    ReasonCode TEXT NOT NULL,
    OccurredUtc TEXT NOT NULL
)
```

### `RolePlayV2ScenarioHistory`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `ScenarioId` | TEXT |  | yes |  |  |
| `CompletedAtUtc` | TEXT |  | yes |  |  |
| `TurnCount` | INTEGER |  | yes | 0 |  |
| `PeakThemeScore` | INTEGER |  | yes | 0 |  |
| `PeakDesireLevel` | INTEGER |  | yes | 0 |  |
| `AverageRestraintLevel` | REAL |  | yes | 0 |  |
| `Notes` | TEXT |  |  |  |  |

Indexes:
- `IX_RolePlayV2ScenarioHistory_Session`: `SessionId`
- `IX_RolePlayV2ScenarioHistory_Session_CompletedUtc`: `SessionId`, `CompletedAtUtc`

```sql
CREATE TABLE RolePlayV2ScenarioHistory (
    Id TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    ScenarioId TEXT NOT NULL,
    CompletedAtUtc TEXT NOT NULL,
    TurnCount INTEGER NOT NULL DEFAULT 0,
    PeakThemeScore INTEGER NOT NULL DEFAULT 0,
    PeakDesireLevel INTEGER NOT NULL DEFAULT 0,
    AverageRestraintLevel REAL NOT NULL DEFAULT 0,
    Notes TEXT NULL
)
```

### `RolePlayV2SemanticEvents`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `InteractionId` | TEXT |  | yes |  |  |
| `EventId` | TEXT |  | yes |  |  |
| `Confidence` | REAL |  | yes | 0 |  |
| `MappingId` | TEXT |  | yes | '' |  |
| `Direction` | TEXT |  | yes | '' |  |
| `ThemeTargetsJson` | TEXT |  | yes | '[]' |  |
| `ProcessedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayV2SemanticEvents_Session`: `SessionId`
- `IX_RolePlayV2SemanticEvents_Session_ProcessedUtc`: `SessionId`, `ProcessedUtc`

```sql
CREATE TABLE RolePlayV2SemanticEvents (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SessionId TEXT NOT NULL,
    InteractionId TEXT NOT NULL,
    EventId TEXT NOT NULL,
    Confidence REAL NOT NULL DEFAULT 0,
    MappingId TEXT NOT NULL DEFAULT '',
    Direction TEXT NOT NULL DEFAULT '',
    ThemeTargetsJson TEXT NOT NULL DEFAULT '[]',
    ProcessedUtc TEXT NOT NULL
)
```

### `RolePlayV2ThemeMachineDiagnostics`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `EventId` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `MachineKey` | TEXT |  | yes |  |  |
| `DefinitionVersion` | INTEGER |  | yes |  |  |
| `EventType` | TEXT |  | yes |  |  |
| `FromStateCode` | TEXT |  |  |  |  |
| `ToStateCode` | TEXT |  |  |  |  |
| `TransitionId` | TEXT |  |  |  |  |
| `ReasonCode` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `OccurredUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayV2ThemeMachineDiagnostics_Session_OccurredUtc`: `SessionId`, `OccurredUtc`

```sql
CREATE TABLE RolePlayV2ThemeMachineDiagnostics (
    EventId TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    ThemeId TEXT NOT NULL,
    MachineKey TEXT NOT NULL,
    DefinitionVersion INTEGER NOT NULL,
    EventType TEXT NOT NULL,
    FromStateCode TEXT NULL,
    ToStateCode TEXT NULL,
    TransitionId TEXT NULL,
    ReasonCode TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    OccurredUtc TEXT NOT NULL
)
```

### `RolePlayV2ThemeScores`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 | yes |  |  |
| `ThemeId` | TEXT | 2 | yes |  |  |
| `ThemeName` | TEXT |  | yes |  |  |
| `Intensity` | TEXT |  | yes | 'None' |  |
| `Score` | REAL |  | yes | 0 |  |
| `Blocked` | INTEGER |  | yes | 0 |  |
| `SuppressedHitCount` | INTEGER |  | yes | 0 |  |
| `IsScenarioCandidate` | INTEGER |  | yes | 0 |  |
| `NarrativeFitScore` | REAL |  | yes | 0 |  |
| `LastCandidateEvaluationTimeUtc` | TEXT |  |  |  |  |
| `CompletionCooldownTurns` | INTEGER |  | yes | 0 |  |
| `BreakdownJson` | TEXT |  | yes | '{}' |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayV2ThemeScores_Session`: `SessionId`

```sql
CREATE TABLE RolePlayV2ThemeScores (
    SessionId TEXT NOT NULL,
    ThemeId TEXT NOT NULL,
    ThemeName TEXT NOT NULL,
    Intensity TEXT NOT NULL DEFAULT 'None',
    Score REAL NOT NULL DEFAULT 0,
    Blocked INTEGER NOT NULL DEFAULT 0,
    SuppressedHitCount INTEGER NOT NULL DEFAULT 0,
    IsScenarioCandidate INTEGER NOT NULL DEFAULT 0,
    NarrativeFitScore REAL NOT NULL DEFAULT 0,
    LastCandidateEvaluationTimeUtc TEXT NULL,
    CompletionCooldownTurns INTEGER NOT NULL DEFAULT 0,
    BreakdownJson TEXT NOT NULL DEFAULT '{}',
    UpdatedUtc TEXT NOT NULL,
    PRIMARY KEY (SessionId, ThemeId)
)
```

### `RolePlayV2ThemeTrackerMeta`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `SessionId` | TEXT | 1 |  |  |  |
| `PrimaryThemeId` | TEXT |  |  |  |  |
| `SecondaryThemeId` | TEXT |  |  |  |  |
| `ThemeSelectionRule` | TEXT |  | yes | 'Top1' |  |
| `ObservedTurnCount` | INTEGER |  | yes | 0 |  |
| `SelectionMinimumTurns` | INTEGER |  | yes | 0 |  |
| `RecentEvidenceJson` | TEXT |  | yes | '[]' |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE RolePlayV2ThemeTrackerMeta (
    SessionId TEXT PRIMARY KEY,
    PrimaryThemeId TEXT NULL,
    SecondaryThemeId TEXT NULL,
    ThemeSelectionRule TEXT NOT NULL DEFAULT 'Top1',
    ObservedTurnCount INTEGER NOT NULL DEFAULT 0,
    SelectionMinimumTurns INTEGER NOT NULL DEFAULT 0,
    RecentEvidenceJson TEXT NOT NULL DEFAULT '[]',
    UpdatedUtc TEXT NOT NULL
)
```

### `RolePlayV2Turns`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `TurnId` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `TurnIndex` | INTEGER |  | yes |  |  |
| `TurnKind` | TEXT |  | yes |  |  |
| `TriggerSource` | TEXT |  | yes |  |  |
| `InitiatedByActorName` | TEXT |  |  |  |  |
| `InputInteractionId` | TEXT |  |  |  |  |
| `OutputInteractionIdsJson` | TEXT |  | yes | '[]' |  |
| `OutputInteractionCount` | INTEGER |  | yes | 0 |  |
| `StartedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `Status` | TEXT |  | yes |  |  |
| `FailureReason` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayV2Turns_Session_TurnIndex`: `SessionId`, `TurnIndex`

```sql
CREATE TABLE RolePlayV2Turns (
    TurnId TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    TurnIndex INTEGER NOT NULL,
    TurnKind TEXT NOT NULL,
    TriggerSource TEXT NOT NULL,
    InitiatedByActorName TEXT NULL,
    InputInteractionId TEXT NULL,
    OutputInteractionIdsJson TEXT NOT NULL DEFAULT '[]',
    OutputInteractionCount INTEGER NOT NULL DEFAULT 0,
    StartedUtc TEXT NOT NULL,
    CompletedUtc TEXT NULL,
    Status TEXT NOT NULL,
    FailureReason TEXT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE (SessionId, TurnIndex)
)
```

### `RolePlayV2UnsupportedSessionErrors`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `ErrorCode` | TEXT |  | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `DetectedSchemaVersion` | TEXT |  |  |  |  |
| `MissingCanonicalStatsJson` | TEXT |  | yes |  |  |
| `RecoveryGuidance` | TEXT |  | yes |  |  |
| `EmittedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_RolePlayV2UnsupportedErrors_Session_EmittedUtc`: `SessionId`, `EmittedUtc`

```sql
CREATE TABLE RolePlayV2UnsupportedSessionErrors (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ErrorCode TEXT NOT NULL,
    SessionId TEXT NOT NULL,
    DetectedSchemaVersion TEXT NULL,
    MissingCanonicalStatsJson TEXT NOT NULL,
    RecoveryGuidance TEXT NOT NULL,
    EmittedUtc TEXT NOT NULL
)
```

### `ScenarioDefinitions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Label` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `Category` | TEXT |  | yes | '' |  |
| `Weight` | INTEGER |  | yes | 1 |  |
| `VariantOf` | TEXT |  | yes | '' |  |
| `IsScenarioDefining` | INTEGER |  | yes | 1 |  |
| `Keywords` | TEXT |  | yes | '[]' |  |
| `DirectionalKeywords` | TEXT |  | yes | '[]' |  |
| `StatAffinities` | TEXT |  | yes | '{}' |  |
| `ScenarioFitRules` | TEXT |  | yes | '' |  |
| `PhaseGuidance` | TEXT |  | yes | '' |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_ScenarioDefinitions_Enabled_Label`: `IsEnabled`, `Label`

```sql
CREATE TABLE ScenarioDefinitions (
    Id TEXT PRIMARY KEY,
    Label TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Category TEXT NOT NULL DEFAULT '',
    Weight INTEGER NOT NULL DEFAULT 1,
    VariantOf TEXT NOT NULL DEFAULT '',
    IsScenarioDefining INTEGER NOT NULL DEFAULT 1,
    Keywords TEXT NOT NULL DEFAULT '[]',
    DirectionalKeywords TEXT NOT NULL DEFAULT '[]',
    StatAffinities TEXT NOT NULL DEFAULT '{}',
    ScenarioFitRules TEXT NOT NULL DEFAULT '',
    PhaseGuidance TEXT NOT NULL DEFAULT '',
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ScenarioEngineSettings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SettingsJson` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE ScenarioEngineSettings (
    Id TEXT PRIMARY KEY,
    SettingsJson TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `Scenarios`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE Scenarios (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `SceneAssetImageEditCompilationAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `EditSessionId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `RawIntent` | TEXT |  | yes |  |  |
| `ClarificationContextJson` | TEXT |  |  |  |  |
| `SourceImageSha256` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ResolvedModelSnapshotJson` | TEXT |  | yes |  |  |
| `CompilerSchemaVersion` | TEXT |  | yes |  |  |
| `SystemPromptVersion` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ParsedResultJson` | TEXT |  |  |  |  |
| `Error` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `RegionJson` | TEXT |  |  |  |  |
| `OutpaintJson` | TEXT |  |  |  |  |

Foreign keys:
- `EditSessionId` → `SceneAssetImageEditSessions`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_SceneAssetImageEditCompilationAttempts_SessionStatus`: `EditSessionId`, `Status`, `Ordinal`

```sql
CREATE TABLE SceneAssetImageEditCompilationAttempts (
    Id TEXT PRIMARY KEY, EditSessionId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    RawIntent TEXT NOT NULL, ClarificationContextJson TEXT NULL, SourceImageSha256 TEXT NOT NULL,
    Status TEXT NOT NULL, ResolvedModelSnapshotJson TEXT NOT NULL, CompilerSchemaVersion TEXT NOT NULL,
    SystemPromptVersion TEXT NOT NULL, RawModelResponse TEXT NULL, ParsedResultJson TEXT NULL,
    Error TEXT NULL, CreatedUtc TEXT NOT NULL, StartedUtc TEXT NULL, CompletedUtc TEXT NULL, RegionJson TEXT NULL, OutpaintJson TEXT NULL,
    FOREIGN KEY (EditSessionId) REFERENCES SceneAssetImageEditSessions(Id) ON DELETE RESTRICT,
    UNIQUE (EditSessionId, Ordinal)
)
```

### `SceneAssetImageEditPromptRevisions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CompilationAttemptId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `Prompt` | TEXT |  | yes |  |  |
| `RevisionKind` | TEXT |  | yes |  |  |
| `PromptSha256` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CompilationAttemptId` → `SceneAssetImageEditCompilationAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_SceneAssetImageEditPromptRevisions_Attempt`: `CompilationAttemptId`, `Ordinal`

```sql
CREATE TABLE SceneAssetImageEditPromptRevisions (
    Id TEXT PRIMARY KEY, CompilationAttemptId TEXT NOT NULL, Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    Prompt TEXT NOT NULL, RevisionKind TEXT NOT NULL, PromptSha256 TEXT NOT NULL, CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (CompilationAttemptId) REFERENCES SceneAssetImageEditCompilationAttempts(Id) ON DELETE RESTRICT,
    UNIQUE (CompilationAttemptId, Ordinal), UNIQUE (CompilationAttemptId, PromptSha256)
)
```

### `SceneAssetImageEditSessions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `AssetId` | TEXT |  | yes |  |  |
| `SourceImageId` | TEXT |  | yes |  |  |
| `SourceImageSha256` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `DescriptionText` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |

Foreign keys:
- `SourceImageId` → `SceneAssetImages`(`Id`) (on update NO ACTION, on delete RESTRICT)
- `AssetId` → `SceneAssets`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_SceneAssetImageEditSessions_Asset`: `AssetId`, `UpdatedUtc`
- `IX_SceneAssetImageEditSessions_Source`: `SourceImageId`, `UpdatedUtc`

```sql
CREATE TABLE SceneAssetImageEditSessions (
    Id TEXT PRIMARY KEY, AssetId TEXT NOT NULL, SourceImageId TEXT NOT NULL,
    SourceImageSha256 TEXT NOT NULL, Status TEXT NOT NULL, DescriptionText TEXT NULL,
    CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL, CompletedUtc TEXT NULL,
    FOREIGN KEY (AssetId) REFERENCES SceneAssets(Id) ON DELETE RESTRICT,
    FOREIGN KEY (SourceImageId) REFERENCES SceneAssetImages(Id) ON DELETE RESTRICT
)
```

### `SceneAssetImages`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `AssetId` | TEXT |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Prompt` | TEXT |  | yes | '' |  |
| `SourceImageId` | TEXT |  |  |  |  |
| `ModelSnapshotJson` | TEXT |  |  |  |  |
| `AssociationMetadataJson` | TEXT |  |  |  |  |
| `FileRelativePath` | TEXT |  |  |  |  |
| `MediaType` | TEXT |  | yes | '' |  |
| `Width` | INTEGER |  |  |  |  |
| `Height` | INTEGER |  |  |  |  |
| `ByteLength` | INTEGER |  | yes | 0 |  |
| `Sha256` | TEXT |  | yes | '' |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `SourceProvenanceJson` | TEXT |  |  |  |  |
| `ProductionApprovalStatus` | TEXT |  |  |  |  |
| `ConsentState` | TEXT |  |  |  |  |
| `LicenseState` | TEXT |  |  |  |  |
| `LicenseLabel` | TEXT |  |  |  |  |
| `ApprovedUseScope` | INTEGER |  |  |  |  |
| `ContentPolicyKey` | TEXT |  |  |  |  |
| `CompatibilityMetadataJson` | TEXT |  |  |  |  |
| `ProductionVersion` | INTEGER |  |  |  |  |
| `CandidateBatchId` | TEXT |  |  |  |  |
| `CandidateDecision` | TEXT |  |  |  |  |
| `CandidateNotes` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ValidationResultJson` | TEXT |  |  |  |  |
| `PipelineStepsJson` | TEXT |  |  |  |  |
| `NegativePrompt` | TEXT |  |  |  |  |
| `PromptCompilerId` | TEXT |  |  |  |  |
| `Seed` | INTEGER |  |  |  |  |
| `TagsJson` | TEXT |  |  |  |  |
| `DisplayName` | TEXT |  |  |  |  |
| `GateResultsJson` | TEXT |  |  |  |  |
| `LocationAnalysisJson` | TEXT |  |  |  |  |
| `LocationAnalyzedSha256` | TEXT |  |  |  |  |
| `LocationAnalyzedUtc` | TEXT |  |  |  |  |
| `SentInstructionSnapshot` | TEXT |  |  |  |  |
| `IsVoyeurView` | INTEGER |  | yes | 0 |  |
| `ImportedFromImageId` | TEXT |  |  |  |  |

Foreign keys:
- `SourceImageId` → `SceneAssetImages`(`Id`) (on update NO ACTION, on delete NO ACTION)
- `AssetId` → `SceneAssets`(`Id`) (on update NO ACTION, on delete NO ACTION)

Indexes:
- `IX_SceneAssetImages_CandidateBatchId`: `CandidateBatchId`, `CreatedUtc`
- `IX_SceneAssetImages_Status`: `Status`
- `IX_SceneAssetImages_AssetId_CreatedUtc`: `AssetId`, `CreatedUtc`

```sql
CREATE TABLE SceneAssetImages (
    Id TEXT PRIMARY KEY,
    AssetId TEXT NOT NULL,
    Kind TEXT NOT NULL,
    Status TEXT NOT NULL,
    Prompt TEXT NOT NULL DEFAULT '',
    SourceImageId TEXT NULL,
    ModelSnapshotJson TEXT NULL,
    AssociationMetadataJson TEXT NULL,
    FileRelativePath TEXT NULL,
    MediaType TEXT NOT NULL DEFAULT '',
    Width INTEGER NULL,
    Height INTEGER NULL,
    ByteLength INTEGER NOT NULL DEFAULT 0,
    Sha256 TEXT NOT NULL DEFAULT '',
    ErrorMessage TEXT NULL,
    SourceProvenanceJson TEXT NULL,
    ProductionApprovalStatus TEXT NULL,
    ConsentState TEXT NULL,
    LicenseState TEXT NULL,
    LicenseLabel TEXT NULL,
    ApprovedUseScope INTEGER NULL,
    ContentPolicyKey TEXT NULL,
    CompatibilityMetadataJson TEXT NULL,
    ProductionVersion INTEGER NULL,
    CandidateBatchId TEXT NULL,
    CandidateDecision TEXT NULL,
    CandidateNotes TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL, ValidationResultJson TEXT NULL, PipelineStepsJson TEXT NULL, NegativePrompt TEXT NULL, PromptCompilerId TEXT NULL, Seed INTEGER NULL, TagsJson TEXT NULL, DisplayName TEXT NULL, GateResultsJson TEXT NULL, LocationAnalysisJson TEXT NULL, LocationAnalyzedSha256 TEXT NULL, LocationAnalyzedUtc TEXT NULL, SentInstructionSnapshot TEXT NULL, IsVoyeurView INTEGER NOT NULL DEFAULT 0, ImportedFromImageId TEXT NULL,
    FOREIGN KEY (AssetId) REFERENCES SceneAssets(Id),
    FOREIGN KEY (SourceImageId) REFERENCES SceneAssetImages(Id)
)
```

### `SceneAssets`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes | '' |  |
| `Kind` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `Prompt` | TEXT |  | yes | '' |  |
| `SourceAssetId` | TEXT |  |  |  |  |
| `ModelSnapshotJson` | TEXT |  |  |  |  |
| `FileRelativePath` | TEXT |  |  |  |  |
| `MediaType` | TEXT |  | yes | '' |  |
| `Width` | INTEGER |  |  |  |  |
| `Height` | INTEGER |  |  |  |  |
| `ByteLength` | INTEGER |  | yes | 0 |  |
| `Sha256` | TEXT |  | yes | '' |  |
| `FaceView` | TEXT |  |  |  |  |
| `IdentityPackId` | TEXT |  |  |  |  |
| `CharacterProfileId` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `Type` | TEXT |  | yes | 'General' |  |
| `IsFinal` | INTEGER |  | yes | 0 |  |
| `DraftGroupId` | TEXT |  |  |  |  |
| `GenerationParamsJson` | TEXT |  |  |  |  |
| `AssociationMetadataJson` | TEXT |  |  |  |  |
| `SourceApprovalDecisionId` | TEXT |  |  |  |  |
| `SourceSceneImageId` | TEXT |  |  |  |  |
| `SourceSha256` | TEXT |  |  |  |  |
| `SourceProvenanceJson` | TEXT |  |  |  |  |
| `ProductionApprovalStatus` | TEXT |  |  |  |  |
| `ConsentState` | TEXT |  |  |  |  |
| `LicenseState` | TEXT |  |  |  |  |
| `LicenseLabel` | TEXT |  |  |  |  |
| `ApprovedUseScope` | INTEGER |  |  |  |  |
| `ContentPolicyKey` | TEXT |  |  |  |  |
| `CompatibilityMetadataJson` | TEXT |  |  |  |  |
| `ProductionVersion` | INTEGER |  |  |  |  |
| `SupersedesAssetId` | TEXT |  |  |  |  |
| `ProductionApprovedUtc` | TEXT |  |  |  |  |
| `CandidateBatchId` | TEXT |  |  |  |  |
| `CandidateDecision` | TEXT |  |  |  |  |
| `CandidateNotes` | TEXT |  |  |  |  |
| `CandidateSourceAssetId` | TEXT |  |  |  |  |
| `IsContainerOnly` | INTEGER |  | yes | 0 |  |
| `ViewDescriptorJson` | TEXT |  |  |  |  |
| `BodyView` | TEXT |  |  |  |  |
| `BodyState` | TEXT |  |  |  |  |
| `ParentAssetId` | TEXT |  |  |  |  |
| `ScenarioLocationId` | TEXT |  |  |  |  |
| `ScenarioId` | TEXT |  |  |  |  |
| `LocationNodeKind` | TEXT |  |  |  |  |
| `NarrativeDescription` | TEXT |  |  |  |  |
| `PathHints` | INTEGER |  |  |  |  |
| `VoyeurNarrativeDescription` | TEXT |  |  |  |  |
| `VoyeurImagePrompt` | TEXT |  |  |  |  |
| `SortOrder` | INTEGER |  |  |  |  |
| `DramaInclude` | INTEGER |  | yes | 1 |  |
| `DramaLocationId` | TEXT |  |  |  |  |
| `DramaPrivacy` | INTEGER |  |  |  |  |
| `DramaAdjacentJson` | TEXT |  |  |  |  |
| `WardrobeHints` | INTEGER |  |  |  |  |
| `DramaFacilitiesJson` | TEXT |  |  |  |  |
| `DramaOpportunity` | TEXT |  |  |  |  |
| `DramaOwnerRole` | TEXT |  |  |  |  |
| `DramaSound` | TEXT |  |  |  |  |
| `DramaSurfacesJson` | TEXT |  |  |  |  |
| `DramaUndressLimit` | TEXT |  |  |  |  |
| `DramaWalkIn` | INTEGER |  |  |  |  |
| `DramaGarmentHints` | TEXT |  |  |  |  |
| `DramaCoverJson` | TEXT |  |  |  |  |
| `DramaVantagesJson` | TEXT |  |  |  |  |
| `DramaSightlinesJson` | TEXT |  |  |  |  |
| `DramaEncounterRisk` | INTEGER |  |  |  |  |
| `DramaRiskNote` | TEXT |  |  |  |  |

Indexes:
- `UX_SceneAssets_ScenarioLocation` (unique, partial): `ScenarioId`, `ScenarioLocationId`
- `UX_SceneAssets_Promotion` (unique, partial): `SourceApprovalDecisionId`, `Type`, `Name`
- `IX_SceneAssets_DraftGroupId`: `DraftGroupId`
- `IX_SceneAssets_IsFinal`: `IsFinal`
- `IX_SceneAssets_Status`: `Status`
- `IX_SceneAssets_IdentityPackId`: `IdentityPackId`

```sql
CREATE TABLE SceneAssets (
    Id                 TEXT PRIMARY KEY,
    Name               TEXT NOT NULL DEFAULT '',
    Kind               TEXT NOT NULL,
    Status             TEXT NOT NULL,
    Prompt             TEXT NOT NULL DEFAULT '',
    SourceAssetId      TEXT NULL,
    ModelSnapshotJson  TEXT NULL,
    FileRelativePath   TEXT NULL,
    MediaType          TEXT NOT NULL DEFAULT '',
    Width              INTEGER NULL,
    Height             INTEGER NULL,
    ByteLength         INTEGER NOT NULL DEFAULT 0,
    Sha256             TEXT NOT NULL DEFAULT '',
    FaceView           TEXT NULL,
    IdentityPackId     TEXT NULL,
    CharacterProfileId TEXT NULL,
    ErrorMessage       TEXT NULL,
    CreatedUtc         TEXT NOT NULL,
    StartedUtc         TEXT NULL,
    CompletedUtc       TEXT NULL,
    UpdatedUtc         TEXT NOT NULL
, Type TEXT NOT NULL DEFAULT 'General', IsFinal INTEGER NOT NULL DEFAULT 0, DraftGroupId TEXT NULL, GenerationParamsJson TEXT NULL, AssociationMetadataJson TEXT NULL, SourceApprovalDecisionId TEXT NULL, SourceSceneImageId TEXT NULL, SourceSha256 TEXT NULL, SourceProvenanceJson TEXT NULL, ProductionApprovalStatus TEXT NULL, ConsentState TEXT NULL, LicenseState TEXT NULL, LicenseLabel TEXT NULL, ApprovedUseScope INTEGER NULL, ContentPolicyKey TEXT NULL, CompatibilityMetadataJson TEXT NULL, ProductionVersion INTEGER NULL, SupersedesAssetId TEXT NULL, ProductionApprovedUtc TEXT NULL, CandidateBatchId TEXT NULL, CandidateDecision TEXT NULL, CandidateNotes TEXT NULL, CandidateSourceAssetId TEXT NULL, IsContainerOnly INTEGER NOT NULL DEFAULT 0, ViewDescriptorJson TEXT NULL, BodyView TEXT NULL, BodyState TEXT NULL, ParentAssetId TEXT NULL, ScenarioLocationId TEXT NULL, ScenarioId TEXT NULL, LocationNodeKind TEXT NULL, NarrativeDescription TEXT NULL, PathHints INTEGER NULL, VoyeurNarrativeDescription TEXT NULL, VoyeurImagePrompt TEXT NULL, SortOrder INTEGER NULL, DramaInclude INTEGER NOT NULL DEFAULT 1, DramaLocationId TEXT NULL, DramaPrivacy INTEGER NULL, DramaAdjacentJson TEXT NULL, WardrobeHints INTEGER NULL, DramaFacilitiesJson TEXT NULL, DramaOpportunity TEXT NULL, DramaOwnerRole TEXT NULL, DramaSound TEXT NULL, DramaSurfacesJson TEXT NULL, DramaUndressLimit TEXT NULL, DramaWalkIn INTEGER NULL, DramaGarmentHints TEXT NULL, DramaCoverJson TEXT NULL, DramaVantagesJson TEXT NULL, DramaSightlinesJson TEXT NULL, DramaEncounterRisk INTEGER NULL, DramaRiskNote TEXT NULL)
```

### `SceneBeatAnalysisAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `OwnerRecordId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `JobId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `SystemPrompt` | TEXT |  | yes |  |  |
| `UserPrompt` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ReasoningContent` | TEXT |  |  |  |  |
| `FinishReason` | TEXT |  |  |  |  |
| `ValidationCode` | TEXT |  |  |  |  |
| `ValidationDetailsJson` | TEXT |  | yes |  |  |
| `DurationMs` | INTEGER |  |  |  |  |
| `InputCharacters` | INTEGER |  | yes |  |  |
| `OutputCharacters` | INTEGER |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `OwnerRecordId` → `SceneBeatCatalogues`(`Id`) (on update NO ACTION, on delete NO ACTION)

Indexes:
- `IX_SceneBeatAnalysisAttempts_Owner`: `OwnerRecordId`, `AttemptNumber`

```sql
CREATE TABLE SceneBeatAnalysisAttempts (
    Id TEXT PRIMARY KEY, OwnerRecordId TEXT NOT NULL, AttemptNumber INTEGER NOT NULL,
    JobId TEXT NOT NULL, Status TEXT NOT NULL, SystemPrompt TEXT NOT NULL, UserPrompt TEXT NOT NULL,
    RawModelResponse TEXT NULL, ReasoningContent TEXT NULL, FinishReason TEXT NULL,
    ValidationCode TEXT NULL, ValidationDetailsJson TEXT NOT NULL, DurationMs INTEGER NULL,
    InputCharacters INTEGER NOT NULL, OutputCharacters INTEGER NULL, CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL, CompletedUtc TEXT NULL, UpdatedUtc TEXT NOT NULL,
    UNIQUE (OwnerRecordId, AttemptNumber), FOREIGN KEY (OwnerRecordId) REFERENCES SceneBeatCatalogues(Id)
)
```

### `SceneBeatCatalogueEntries`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `CatalogueId` | TEXT | 1 | yes |  |  |
| `BeatId` | TEXT | 2 | yes |  |  |
| `BeatOrder` | INTEGER |  | yes |  |  |
| `Label` | TEXT |  | yes |  |  |
| `BeatSynopsis` | TEXT |  | yes |  |  |
| `PrimaryLocation` | TEXT |  | yes |  |  |
| `ParticipantSummaryJson` | TEXT |  | yes |  |  |
| `EvidenceInteractionIdsJson` | TEXT |  | yes |  |  |
| `ContentTagsJson` | TEXT |  | yes |  |  |

Foreign keys:
- `CatalogueId` → `SceneBeatCatalogues`(`Id`) (on update NO ACTION, on delete NO ACTION)

```sql
CREATE TABLE SceneBeatCatalogueEntries (
    CatalogueId TEXT NOT NULL, BeatId TEXT NOT NULL, BeatOrder INTEGER NOT NULL,
    Label TEXT NOT NULL, BeatSynopsis TEXT NOT NULL, PrimaryLocation TEXT NOT NULL,
    ParticipantSummaryJson TEXT NOT NULL, EvidenceInteractionIdsJson TEXT NOT NULL,
    ContentTagsJson TEXT NOT NULL,
    PRIMARY KEY (CatalogueId, BeatId), UNIQUE (CatalogueId, BeatOrder),
    FOREIGN KEY (CatalogueId) REFERENCES SceneBeatCatalogues(Id)
)
```

### `SceneBeatCatalogues`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `TurnId` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CurrentAttemptId` | TEXT |  |  |  |  |
| `SchemaVersion` | INTEGER |  | yes |  |  |
| `PromptContractVersion` | TEXT |  | yes |  |  |
| `InputSnapshotJson` | TEXT |  | yes |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `ExecutionSettingsJson` | TEXT |  | yes |  |  |
| `ErrorCode` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SceneBeatCatalogues_SessionTurn`: `SessionId`, `TurnId`, `Version`

```sql
CREATE TABLE SceneBeatCatalogues (
    Id TEXT PRIMARY KEY, SessionId TEXT NOT NULL, TurnId TEXT NOT NULL,
    Version INTEGER NOT NULL, Status TEXT NOT NULL, CurrentAttemptId TEXT NULL,
    SchemaVersion INTEGER NOT NULL, PromptContractVersion TEXT NOT NULL,
    InputSnapshotJson TEXT NOT NULL, ModelIdentifier TEXT NULL, ProviderName TEXT NULL,
    ExecutionSettingsJson TEXT NOT NULL, ErrorCode TEXT NULL, ErrorMessage TEXT NULL,
    CreatedUtc TEXT NOT NULL, StartedUtc TEXT NULL, CompletedUtc TEXT NULL, UpdatedUtc TEXT NOT NULL,
    UNIQUE (SessionId, TurnId, Version)
)
```

### `SceneBeatDialogueCues`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `ItemOrder` | INTEGER |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |

```sql
CREATE TABLE SceneBeatDialogueCues (
    Id TEXT PRIMARY KEY, BeatProductionPlanId TEXT NOT NULL, ItemOrder INTEGER NOT NULL,
    Kind TEXT NOT NULL, PayloadJson TEXT NOT NULL, UNIQUE (BeatProductionPlanId, ItemOrder)
)
```

### `SceneBeatProductionAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `OwnerRecordId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `JobId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `SystemPrompt` | TEXT |  | yes |  |  |
| `UserPrompt` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ReasoningContent` | TEXT |  |  |  |  |
| `FinishReason` | TEXT |  |  |  |  |
| `ValidationCode` | TEXT |  |  |  |  |
| `ValidationDetailsJson` | TEXT |  | yes |  |  |
| `DurationMs` | INTEGER |  |  |  |  |
| `InputCharacters` | INTEGER |  | yes |  |  |
| `OutputCharacters` | INTEGER |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `PromptBuildDurationMs` | INTEGER |  |  |  |  |
| `PromptUtf8Bytes` | INTEGER |  |  |  |  |
| `SystemPromptCharacters` | INTEGER |  |  |  |  |
| `UserPromptCharacters` | INTEGER |  |  |  |  |
| `QueueWaitMs` | INTEGER |  |  |  |  |
| `ProviderHeadersWaitMs` | INTEGER |  |  |  |  |
| `ResponseBodyReadMs` | INTEGER |  |  |  |  |
| `ResponseBytes` | INTEGER |  |  |  |  |
| `ProviderJsonDeserializationMs` | INTEGER |  |  |  |  |
| `ValidationDurationMs` | INTEGER |  |  |  |  |
| `ProviderUsageJson` | TEXT |  |  |  |  |

```sql
CREATE TABLE SceneBeatProductionAttempts (
    Id TEXT PRIMARY KEY, OwnerRecordId TEXT NOT NULL, AttemptNumber INTEGER NOT NULL,
    JobId TEXT NOT NULL, Status TEXT NOT NULL, SystemPrompt TEXT NOT NULL, UserPrompt TEXT NOT NULL,
    RawModelResponse TEXT NULL, ReasoningContent TEXT NULL, FinishReason TEXT NULL,
    ValidationCode TEXT NULL, ValidationDetailsJson TEXT NOT NULL, DurationMs INTEGER NULL,
    InputCharacters INTEGER NOT NULL, OutputCharacters INTEGER NULL, CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL, CompletedUtc TEXT NULL, UpdatedUtc TEXT NOT NULL, PromptBuildDurationMs INTEGER NULL, PromptUtf8Bytes INTEGER NULL, SystemPromptCharacters INTEGER NULL, UserPromptCharacters INTEGER NULL, QueueWaitMs INTEGER NULL, ProviderHeadersWaitMs INTEGER NULL, ResponseBodyReadMs INTEGER NULL, ResponseBytes INTEGER NULL, ProviderJsonDeserializationMs INTEGER NULL, ValidationDurationMs INTEGER NULL, ProviderUsageJson TEXT NULL,
    UNIQUE (OwnerRecordId, AttemptNumber)
)
```

### `SceneBeatProductionPlans`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CatalogueId` | TEXT |  | yes |  |  |
| `BeatId` | TEXT |  | yes |  |  |
| `CatalogueVersion` | INTEGER |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CurrentAttemptId` | TEXT |  |  |  |  |
| `SchemaVersion` | INTEGER |  | yes |  |  |
| `PromptContractVersion` | TEXT |  | yes |  |  |
| `SourceSnapshotJson` | TEXT |  | yes |  |  |
| `NarrativeArcJson` | TEXT |  | yes |  |  |
| `TimelineJson` | TEXT |  | yes |  |  |
| `NarrationCuesJson` | TEXT |  | yes |  |  |
| `DialogueCuesJson` | TEXT |  | yes |  |  |
| `AmbiencePlanJson` | TEXT |  | yes |  |  |
| `SoundEventCuesJson` | TEXT |  | yes |  |  |
| `MusicPlanJson` | TEXT |  | yes |  |  |
| `ActionArcJson` | TEXT |  | yes |  |  |
| `StartContinuityJson` | TEXT |  | yes |  |  |
| `EndContinuityJson` | TEXT |  | yes |  |  |
| `TypedReferencesJson` | TEXT |  | yes |  |  |
| `VideoCoveragePlansJson` | TEXT |  | yes |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `ExecutionSettingsJson` | TEXT |  | yes |  |  |
| `ErrorCode` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SceneBeatProductionPlans_Parent`: `CatalogueId`, `BeatId`, `Version`

```sql
CREATE TABLE SceneBeatProductionPlans (
    Id TEXT PRIMARY KEY, CatalogueId TEXT NOT NULL, BeatId TEXT NOT NULL,
    CatalogueVersion INTEGER NOT NULL, Version INTEGER NOT NULL, Status TEXT NOT NULL,
    CurrentAttemptId TEXT NULL, SchemaVersion INTEGER NOT NULL, PromptContractVersion TEXT NOT NULL,
    SourceSnapshotJson TEXT NOT NULL, NarrativeArcJson TEXT NOT NULL, TimelineJson TEXT NOT NULL,
    NarrationCuesJson TEXT NOT NULL, DialogueCuesJson TEXT NOT NULL, AmbiencePlanJson TEXT NOT NULL,
    SoundEventCuesJson TEXT NOT NULL, MusicPlanJson TEXT NOT NULL, ActionArcJson TEXT NOT NULL,
    StartContinuityJson TEXT NOT NULL, EndContinuityJson TEXT NOT NULL,
    TypedReferencesJson TEXT NOT NULL, VideoCoveragePlansJson TEXT NOT NULL,
    ModelIdentifier TEXT NULL, ProviderName TEXT NULL, ExecutionSettingsJson TEXT NOT NULL,
    ErrorCode TEXT NULL, ErrorMessage TEXT NULL, CreatedUtc TEXT NOT NULL, StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL, UpdatedUtc TEXT NOT NULL,
    UNIQUE (CatalogueId, BeatId, Version)
)
```

### `SceneBeatSoundCues`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `ItemOrder` | INTEGER |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |

```sql
CREATE TABLE SceneBeatSoundCues (
    Id TEXT PRIMARY KEY, BeatProductionPlanId TEXT NOT NULL, ItemOrder INTEGER NOT NULL,
    Kind TEXT NOT NULL, PayloadJson TEXT NOT NULL, UNIQUE (BeatProductionPlanId, ItemOrder)
)
```

### `SceneImageAttemptRetentionPolicies`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | INTEGER | 1 |  |  |  |
| `Mode` | TEXT |  | yes |  |  |
| `RejectedRetentionDays` | INTEGER |  |  |  |  |
| `UpdatedBy` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |

```sql
CREATE TABLE SceneImageAttemptRetentionPolicies (
    Id INTEGER PRIMARY KEY CHECK (Id = 1),
    Mode TEXT NOT NULL CHECK (Mode IN ('Manual', 'Automatic')),
    RejectedRetentionDays INTEGER NULL,
    UpdatedBy TEXT NOT NULL CHECK (length(trim(UpdatedBy)) > 0),
    UpdatedUtc TEXT NOT NULL,
    Version INTEGER NOT NULL CHECK (Version > 0),
    CHECK ((Mode = 'Manual' AND RejectedRetentionDays IS NULL)
        OR (Mode = 'Automatic' AND RejectedRetentionDays BETWEEN 1 AND 3650))
)
```

### `SceneImageBeatAnalyses`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `TurnId` | TEXT |  | yes |  |  |
| `AnchorInteractionId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `BeatsJson` | TEXT |  | yes |  |  |
| `InputSnapshotJson` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ReasoningContent` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SceneImageBeatAnalyses_SessionTurn`: `SessionId`, `TurnId`

```sql
CREATE TABLE SceneImageBeatAnalyses (
    Id                  TEXT PRIMARY KEY,
    SessionId           TEXT NOT NULL,
    TurnId              TEXT NOT NULL,
    AnchorInteractionId TEXT NOT NULL,
    Status              TEXT NOT NULL,
    BeatsJson           TEXT NOT NULL,
    InputSnapshotJson   TEXT NOT NULL,
    RawModelResponse    TEXT NULL,
    ReasoningContent    TEXT NULL,
    ModelIdentifier     TEXT NULL,
    ErrorMessage        TEXT NULL,
    CreatedUtc          TEXT NOT NULL,
    UpdatedUtc          TEXT NOT NULL,
    UNIQUE (SessionId, TurnId)
)
```

### `SceneImageEditCompilationAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `EditSessionId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `RawIntent` | TEXT |  | yes |  |  |
| `ClarificationContextJson` | TEXT |  |  |  |  |
| `SourceImageSha256` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ResolvedModelSnapshotJson` | TEXT |  | yes |  |  |
| `CompilerSchemaVersion` | TEXT |  | yes |  |  |
| `SystemPromptVersion` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ParsedResultJson` | TEXT |  |  |  |  |
| `Error` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `RegionJson` | TEXT |  |  |  |  |
| `OutpaintJson` | TEXT |  |  |  |  |

Foreign keys:
- `EditSessionId` → `SceneImageEditSessions`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_SceneImageEditCompilationAttempts_SessionStatus`: `EditSessionId`, `Status`, `Ordinal`

```sql
CREATE TABLE SceneImageEditCompilationAttempts (
    Id TEXT PRIMARY KEY,
    EditSessionId TEXT NOT NULL,
    Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    RawIntent TEXT NOT NULL,
    ClarificationContextJson TEXT NULL,
    SourceImageSha256 TEXT NOT NULL,
    Status TEXT NOT NULL,
    ResolvedModelSnapshotJson TEXT NOT NULL,
    CompilerSchemaVersion TEXT NOT NULL,
    SystemPromptVersion TEXT NOT NULL,
    RawModelResponse TEXT NULL,
    ParsedResultJson TEXT NULL,
    Error TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL, RegionJson TEXT NULL, OutpaintJson TEXT NULL,
    FOREIGN KEY (EditSessionId) REFERENCES SceneImageEditSessions(Id) ON DELETE RESTRICT,
    UNIQUE (EditSessionId, Ordinal)
)
```

### `SceneImageEditPromptRevisions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CompilationAttemptId` | TEXT |  | yes |  |  |
| `Ordinal` | INTEGER |  | yes |  |  |
| `Prompt` | TEXT |  | yes |  |  |
| `RevisionKind` | TEXT |  | yes |  |  |
| `PromptSha256` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `CompilationAttemptId` → `SceneImageEditCompilationAttempts`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_SceneImageEditPromptRevisions_Attempt`: `CompilationAttemptId`, `Ordinal`

```sql
CREATE TABLE SceneImageEditPromptRevisions (
    Id TEXT PRIMARY KEY,
    CompilationAttemptId TEXT NOT NULL,
    Ordinal INTEGER NOT NULL CHECK (Ordinal >= 0),
    Prompt TEXT NOT NULL,
    RevisionKind TEXT NOT NULL,
    PromptSha256 TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    FOREIGN KEY (CompilationAttemptId) REFERENCES SceneImageEditCompilationAttempts(Id) ON DELETE RESTRICT,
    UNIQUE (CompilationAttemptId, Ordinal),
    UNIQUE (CompilationAttemptId, PromptSha256)
)
```

### `SceneImageEditSessions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SourceImageId` | TEXT |  | yes |  |  |
| `SourceImageSha256` | TEXT |  | yes |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `InteractionId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `DescriptionText` | TEXT |  |  |  |  |

Indexes:
- `IX_SceneImageEditSessions_Session`: `SessionId`, `UpdatedUtc`
- `IX_SceneImageEditSessions_Source`: `SourceImageId`

```sql
CREATE TABLE SceneImageEditSessions (
    Id TEXT PRIMARY KEY,
    SourceImageId TEXT NOT NULL,
    SourceImageSha256 TEXT NOT NULL,
    SessionId TEXT NOT NULL,
    InteractionId TEXT NOT NULL,
    Status TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    CompletedUtc TEXT NULL
, DescriptionText TEXT NULL)
```

### `SceneImageProductionGroups`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `InteractionId` | TEXT |  | yes |  |  |
| `CatalogueId` | TEXT |  | yes |  |  |
| `BeatId` | TEXT |  | yes |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `BeatProductionPlanVersion` | INTEGER |  | yes |  |  |
| `MomentSetId` | TEXT |  | yes |  |  |
| `MomentSetVersion` | INTEGER |  | yes |  |  |
| `MomentId` | TEXT |  | yes |  |  |
| `MomentEnrichmentId` | TEXT |  | yes |  |  |
| `MomentEnrichmentRevision` | INTEGER |  | yes |  |  |
| `Pov` | TEXT |  | yes |  |  |
| `CameraIntentSnapshotJson` | TEXT |  |  |  |  |
| `Status` | TEXT |  | yes |  |  |
| `IdentityPolicy` | TEXT |  | yes |  |  |
| `IdentitySkipReason` | TEXT |  |  |  |  |
| `CurrentApprovedDecisionId` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `LocationBackdropJson` | TEXT |  |  |  |  |
| `PromptDraftJson` | TEXT |  |  |  |  |

Foreign keys:
- `MomentEnrichmentId` → `SceneMomentEnrichments`(`Id`) (on update NO ACTION, on delete NO ACTION)

Indexes:
- `IX_SceneImageProductionGroups_Lineage`: `CatalogueId`, `BeatProductionPlanId`, `BeatProductionPlanVersion`, `MomentSetId`, `MomentSetVersion`, `MomentId`, `MomentEnrichmentId`, `MomentEnrichmentRevision`
- `IX_SceneImageProductionGroups_SessionInteraction`: `SessionId`, `InteractionId`, `CreatedUtc`
- `UX_SceneImageProductionGroups_CurrentMomentPov` (unique, partial): `MomentEnrichmentId`, `Pov`

```sql
CREATE TABLE SceneImageProductionGroups (
    Id TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    InteractionId TEXT NOT NULL,
    CatalogueId TEXT NOT NULL,
    BeatId TEXT NOT NULL,
    BeatProductionPlanId TEXT NOT NULL,
    BeatProductionPlanVersion INTEGER NOT NULL CHECK (BeatProductionPlanVersion > 0),
    MomentSetId TEXT NOT NULL,
    MomentSetVersion INTEGER NOT NULL CHECK (MomentSetVersion > 0),
    MomentId TEXT NOT NULL,
    MomentEnrichmentId TEXT NOT NULL,
    MomentEnrichmentRevision INTEGER NOT NULL CHECK (MomentEnrichmentRevision > 0),
    Pov TEXT NOT NULL CHECK (length(trim(Pov)) > 0),
    CameraIntentSnapshotJson TEXT NULL,
    Status TEXT NOT NULL CHECK (Status IN ('Draft', 'InProgress', 'Review', 'Approved', 'Archived')),
    IdentityPolicy TEXT NOT NULL CHECK (IdentityPolicy IN ('Required', 'SkippedByUser')),
    IdentitySkipReason TEXT NULL,
    CurrentApprovedDecisionId TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL, LocationBackdropJson TEXT NULL, PromptDraftJson TEXT NULL,
    CHECK (
        (IdentityPolicy = 'Required' AND IdentitySkipReason IS NULL)
        OR (IdentityPolicy = 'SkippedByUser' AND length(trim(IdentitySkipReason)) > 0)),
    FOREIGN KEY (MomentEnrichmentId) REFERENCES SceneMomentEnrichments(Id)
)
```

### `SceneImagePrompts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `InteractionId` | TEXT |  | yes |  |  |
| `SettingsJson` | TEXT |  | yes |  |  |
| `InputExcerpt` | TEXT |  | yes |  |  |
| `OutputPrompt` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `RefineInstruction` | TEXT |  |  |  |  |
| `BeatAnalysisId` | TEXT |  | yes | '' |  |
| `BeatSnapshotJson` | TEXT |  | yes | '{}' |  |
| `Pov` | TEXT |  | yes | '' |  |
| `ProductionGroupId` | TEXT |  |  |  |  |
| `CompiledMediaBriefId` | TEXT |  |  |  |  |
| `PromptStyle` | INTEGER |  | yes | 0 |  |
| `PromptSource` | INTEGER |  | yes | 0 |  |
| `UserIntent` | TEXT |  |  |  |  |

Indexes:
- `IX_SceneImagePrompts_SessionInteraction`: `SessionId`, `InteractionId`

```sql
CREATE TABLE SceneImagePrompts (
    Id               TEXT PRIMARY KEY,
    SessionId        TEXT NOT NULL,
    InteractionId    TEXT NOT NULL,
    SettingsJson     TEXT NOT NULL,
    InputExcerpt     TEXT NOT NULL,
    OutputPrompt     TEXT NOT NULL,
    Status           TEXT NOT NULL,
    ModelIdentifier  TEXT NULL,
    ErrorMessage     TEXT NULL,
    CreatedUtc       TEXT NOT NULL,
    UpdatedUtc       TEXT NOT NULL
, RefineInstruction TEXT NULL, BeatAnalysisId TEXT NOT NULL DEFAULT '', BeatSnapshotJson TEXT NOT NULL DEFAULT '{}', Pov TEXT NOT NULL DEFAULT '', ProductionGroupId TEXT NULL, CompiledMediaBriefId TEXT NULL, PromptStyle INTEGER NOT NULL DEFAULT 0, PromptSource INTEGER NOT NULL DEFAULT 0, UserIntent TEXT NULL)
```

### `SceneImageReferenceAssets`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `IdentityPackId` | TEXT |  | yes |  |  |
| `AssetKind` | TEXT |  | yes |  |  |
| `FileRelativePath` | TEXT |  | yes |  |  |
| `MediaType` | TEXT |  | yes |  |  |
| `Width` | INTEGER |  |  |  |  |
| `Height` | INTEGER |  |  |  |  |
| `ByteLength` | INTEGER |  | yes |  |  |
| `Sha256` | TEXT |  | yes |  |  |
| `SourceLabel` | TEXT |  | yes | '' |  |
| `ConsentState` | TEXT |  | yes |  |  |
| `IsApproved` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `FaceView` | TEXT |  |  |  |  |
| `QualityRating` | TEXT |  | yes | 'NotRated' |  |
| `QualityNotes` | TEXT |  | yes | '' |  |
| `BodyView` | TEXT |  |  |  |  |
| `BodyState` | TEXT |  |  |  |  |
| `ViewDescriptorJson` | TEXT |  |  |  |  |

Foreign keys:
- `IdentityPackId` → `CharacterImageIdentityPacks`(`Id`) (on update NO ACTION, on delete RESTRICT)

Indexes:
- `IX_SceneImageReferenceAssets_Pack`: `IdentityPackId`

```sql
CREATE TABLE SceneImageReferenceAssets (
    Id TEXT PRIMARY KEY,
    IdentityPackId TEXT NOT NULL,
    AssetKind TEXT NOT NULL,
    FileRelativePath TEXT NOT NULL,
    MediaType TEXT NOT NULL,
    Width INTEGER NULL,
    Height INTEGER NULL,
    ByteLength INTEGER NOT NULL,
    Sha256 TEXT NOT NULL,
    SourceLabel TEXT NOT NULL DEFAULT '',
    ConsentState TEXT NOT NULL,
    IsApproved INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL, FaceView TEXT NULL, QualityRating TEXT NOT NULL DEFAULT 'NotRated', QualityNotes TEXT NOT NULL DEFAULT '', BodyView TEXT NULL, BodyState TEXT NULL, ViewDescriptorJson TEXT NULL,
    FOREIGN KEY (IdentityPackId) REFERENCES CharacterImageIdentityPacks(Id) ON DELETE RESTRICT
)
```

### `SceneImages`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `InteractionId` | TEXT |  | yes |  |  |
| `PromptRecordId` | TEXT |  | yes |  |  |
| `PromptSnapshot` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `FileRelativePath` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `ContentPolicy` | TEXT |  | yes |  |  |
| `ImageSize` | TEXT |  |  |  |  |
| `Style` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `RegenerateOfId` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `SettingsJson` | TEXT |  | yes | '{}' |  |
| `BeatId` | TEXT |  |  |  |  |
| `Pov` | TEXT |  |  |  |  |
| `Operation` | TEXT |  | yes | 'Generate' |  |
| `SourceImageId` | TEXT |  |  |  |  |
| `EditSessionId` | TEXT |  |  |  |  |
| `EditCompilationAttemptId` | TEXT |  |  |  |  |
| `EditPromptRevisionId` | TEXT |  |  |  |  |
| `EditIntentSnapshot` | TEXT |  |  |  |  |
| `EditCompilerProvenanceJson` | TEXT |  |  |  |  |
| `RenderMode` | TEXT |  | yes | 'PromptOnly' |  |
| `IdentityPackId` | TEXT |  |  |  |  |
| `IdentityPacksJson` | TEXT |  |  |  |  |
| `ProductionGroupId` | TEXT |  |  |  |  |
| `CompiledMediaBriefId` | TEXT |  |  |  |  |
| `ProductionStage` | TEXT |  |  |  |  |
| `Disposition` | TEXT |  |  |  |  |
| `CatalogueId` | TEXT |  |  |  |  |
| `BeatProductionPlanId` | TEXT |  |  |  |  |
| `BeatProductionPlanVersion` | INTEGER |  |  |  |  |
| `MomentSetId` | TEXT |  |  |  |  |
| `MomentSetVersion` | INTEGER |  |  |  |  |
| `MomentId` | TEXT |  |  |  |  |
| `MomentEnrichmentId` | TEXT |  |  |  |  |
| `MomentEnrichmentRevision` | INTEGER |  |  |  |  |
| `TypedReferenceSnapshotJson` | TEXT |  |  |  |  |
| `Sha256` | TEXT |  |  |  |  |
| `BytesPurgedUtc` | TEXT |  |  |  |  |
| `DispositionUpdatedUtc` | TEXT |  |  |  |  |
| `RequestedModelId` | TEXT |  |  |  |  |
| `FinishChangeClass` | TEXT |  |  |  |  |
| `IdentityStale` | INTEGER |  | yes | 0 |  |
| `IdentityReferenceBindingsJson` | TEXT |  |  |  |  |
| `AppliedReferenceBindingsJson` | TEXT |  |  |  |  |
| `DisplayName` | TEXT |  |  |  |  |
| `TagsJson` | TEXT |  |  |  |  |
| `SentInstructionSnapshot` | TEXT |  |  |  |  |
| `Seed` | INTEGER |  |  |  |  |

Indexes:
- `IX_SceneImages_ProductionGroup`: `ProductionGroupId`, `CreatedUtc`
- `IX_SceneImages_Interaction`: `SessionId`, `InteractionId`
- `IX_SceneImages_Session`: `SessionId`

```sql
CREATE TABLE SceneImages (
    Id               TEXT PRIMARY KEY,
    SessionId        TEXT NOT NULL,
    InteractionId    TEXT NOT NULL,
    PromptRecordId   TEXT NOT NULL,
    PromptSnapshot   TEXT NOT NULL,
    Status           TEXT NOT NULL,
    FileRelativePath TEXT NULL,
    ModelIdentifier  TEXT NULL,
    ProviderName     TEXT NULL,
    ContentPolicy    TEXT NOT NULL,
    ImageSize        TEXT NULL,
    Style            TEXT NULL,
    ErrorMessage     TEXT NULL,
    RegenerateOfId   TEXT NULL,
    CreatedUtc       TEXT NOT NULL,
    StartedUtc       TEXT NULL,
    CompletedUtc     TEXT NULL,
    UpdatedUtc       TEXT NOT NULL
, SettingsJson TEXT NOT NULL DEFAULT '{}', BeatId TEXT NULL, Pov TEXT NULL, Operation TEXT NOT NULL DEFAULT 'Generate', SourceImageId TEXT NULL, EditSessionId TEXT NULL, EditCompilationAttemptId TEXT NULL, EditPromptRevisionId TEXT NULL, EditIntentSnapshot TEXT NULL, EditCompilerProvenanceJson TEXT NULL, RenderMode TEXT NOT NULL DEFAULT 'PromptOnly', IdentityPackId TEXT NULL, IdentityPacksJson TEXT NULL, ProductionGroupId TEXT NULL, CompiledMediaBriefId TEXT NULL, ProductionStage TEXT NULL, Disposition TEXT NULL, CatalogueId TEXT NULL, BeatProductionPlanId TEXT NULL, BeatProductionPlanVersion INTEGER NULL, MomentSetId TEXT NULL, MomentSetVersion INTEGER NULL, MomentId TEXT NULL, MomentEnrichmentId TEXT NULL, MomentEnrichmentRevision INTEGER NULL, TypedReferenceSnapshotJson TEXT NULL, Sha256 TEXT NULL, BytesPurgedUtc TEXT NULL, DispositionUpdatedUtc TEXT NULL, RequestedModelId TEXT NULL, FinishChangeClass TEXT NULL, IdentityStale INTEGER NOT NULL DEFAULT 0, IdentityReferenceBindingsJson TEXT NULL, AppliedReferenceBindingsJson TEXT NULL, DisplayName TEXT NULL, TagsJson TEXT NULL, SentInstructionSnapshot TEXT NULL, Seed INTEGER NULL)
```

### `SceneLoras`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `FileName` | TEXT |  | yes |  |  |
| `DisplayName` | TEXT |  | yes |  |  |
| `SceneImageModelFamily` | TEXT |  | yes |  |  |
| `Category` | TEXT |  | yes |  |  |
| `DefaultStrength` | REAL |  | yes |  |  |
| `IsEnabled` | INTEGER |  | yes |  |  |
| `Notes` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `TriggerToken` | TEXT |  |  |  |  |

Indexes:
- `IX_SceneLoras_Family`: `SceneImageModelFamily`, `IsEnabled`, `Category`

```sql
CREATE TABLE SceneLoras (
    Id TEXT PRIMARY KEY,
    FileName TEXT NOT NULL,
    DisplayName TEXT NOT NULL,
    SceneImageModelFamily TEXT NOT NULL,
    Category TEXT NOT NULL,
    DefaultStrength REAL NOT NULL CHECK (DefaultStrength > 0),
    IsEnabled INTEGER NOT NULL CHECK (IsEnabled IN (0, 1)),
    Notes TEXT NULL,
    CreatedUtc TEXT NOT NULL, TriggerToken TEXT NULL,
    UNIQUE (SceneImageModelFamily, FileName)
)
```

### `SceneMomentDiscoveryAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `OwnerRecordId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `JobId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `SystemPrompt` | TEXT |  | yes |  |  |
| `UserPrompt` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ReasoningContent` | TEXT |  |  |  |  |
| `FinishReason` | TEXT |  |  |  |  |
| `ValidationCode` | TEXT |  |  |  |  |
| `ValidationDetailsJson` | TEXT |  | yes |  |  |
| `DurationMs` | INTEGER |  |  |  |  |
| `InputCharacters` | INTEGER |  | yes |  |  |
| `OutputCharacters` | INTEGER |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `OwnerRecordId` → `SceneMomentSets`(`Id`) (on update NO ACTION, on delete NO ACTION)

```sql
CREATE TABLE SceneMomentDiscoveryAttempts (
    Id TEXT PRIMARY KEY,
    OwnerRecordId TEXT NOT NULL,
    AttemptNumber INTEGER NOT NULL,
    JobId TEXT NOT NULL,
    Status TEXT NOT NULL,
    SystemPrompt TEXT NOT NULL,
    UserPrompt TEXT NOT NULL,
    RawModelResponse TEXT NULL,
    ReasoningContent TEXT NULL,
    FinishReason TEXT NULL,
    ValidationCode TEXT NULL,
    ValidationDetailsJson TEXT NOT NULL,
    DurationMs INTEGER NULL,
    InputCharacters INTEGER NOT NULL,
    OutputCharacters INTEGER NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE(OwnerRecordId, AttemptNumber),
    FOREIGN KEY(OwnerRecordId) REFERENCES SceneMomentSets(Id)
)
```

### `SceneMomentEnrichmentAttempts`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `OwnerRecordId` | TEXT |  | yes |  |  |
| `AttemptNumber` | INTEGER |  | yes |  |  |
| `JobId` | TEXT |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `SystemPrompt` | TEXT |  | yes |  |  |
| `UserPrompt` | TEXT |  | yes |  |  |
| `RawModelResponse` | TEXT |  |  |  |  |
| `ReasoningContent` | TEXT |  |  |  |  |
| `FinishReason` | TEXT |  |  |  |  |
| `ValidationCode` | TEXT |  |  |  |  |
| `ValidationDetailsJson` | TEXT |  | yes |  |  |
| `DurationMs` | INTEGER |  |  |  |  |
| `InputCharacters` | INTEGER |  | yes |  |  |
| `OutputCharacters` | INTEGER |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `OwnerRecordId` → `SceneMomentEnrichments`(`Id`) (on update NO ACTION, on delete NO ACTION)

```sql
CREATE TABLE SceneMomentEnrichmentAttempts (
    Id TEXT PRIMARY KEY,
    OwnerRecordId TEXT NOT NULL,
    AttemptNumber INTEGER NOT NULL,
    JobId TEXT NOT NULL,
    Status TEXT NOT NULL,
    SystemPrompt TEXT NOT NULL,
    UserPrompt TEXT NOT NULL,
    RawModelResponse TEXT NULL,
    ReasoningContent TEXT NULL,
    FinishReason TEXT NULL,
    ValidationCode TEXT NULL,
    ValidationDetailsJson TEXT NOT NULL,
    DurationMs INTEGER NULL,
    InputCharacters INTEGER NOT NULL,
    OutputCharacters INTEGER NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE (OwnerRecordId, AttemptNumber),
    FOREIGN KEY (OwnerRecordId) REFERENCES SceneMomentEnrichments(Id)
)
```

### `SceneMomentEnrichments`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CatalogueId` | TEXT |  | yes |  |  |
| `BeatId` | TEXT |  | yes |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `BeatProductionPlanVersion` | INTEGER |  | yes |  |  |
| `MomentSetId` | TEXT |  | yes |  |  |
| `MomentSetVersion` | INTEGER |  | yes |  |  |
| `MomentId` | TEXT |  | yes |  |  |
| `Revision` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CurrentAttemptId` | TEXT |  |  |  |  |
| `SchemaVersion` | INTEGER |  | yes |  |  |
| `PromptContractVersion` | TEXT |  | yes |  |  |
| `MomentSnapshotJson` | TEXT |  | yes |  |  |
| `TurnEvidenceSnapshotJson` | TEXT |  | yes |  |  |
| `FrozenStateContractJson` | TEXT |  |  |  |  |
| `InstantaneousSoundEventsJson` | TEXT |  |  |  |  |
| `VideoKeyStateJson` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `ExecutionSettingsJson` | TEXT |  | yes |  |  |
| `ErrorCode` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `UX_SceneMomentEnrichments_Current` (unique, partial): `MomentSetId`, `MomentId`
- `IX_SceneMomentEnrichments_Current`: `MomentSetId`, `MomentId`, `Revision`

```sql
CREATE TABLE SceneMomentEnrichments (
    Id TEXT PRIMARY KEY,
    CatalogueId TEXT NOT NULL,
    BeatId TEXT NOT NULL,
    BeatProductionPlanId TEXT NOT NULL,
    BeatProductionPlanVersion INTEGER NOT NULL,
    MomentSetId TEXT NOT NULL,
    MomentSetVersion INTEGER NOT NULL,
    MomentId TEXT NOT NULL,
    Revision INTEGER NOT NULL,
    Status TEXT NOT NULL,
    CurrentAttemptId TEXT NULL,
    SchemaVersion INTEGER NOT NULL,
    PromptContractVersion TEXT NOT NULL,
    MomentSnapshotJson TEXT NOT NULL,
    TurnEvidenceSnapshotJson TEXT NOT NULL,
    FrozenStateContractJson TEXT NULL,
    InstantaneousSoundEventsJson TEXT NULL,
    VideoKeyStateJson TEXT NULL,
    ModelIdentifier TEXT NULL,
    ProviderName TEXT NULL,
    ExecutionSettingsJson TEXT NOT NULL,
    ErrorCode TEXT NULL,
    ErrorMessage TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE (MomentSetId, MomentId, Revision)
)
```

### `SceneMomentLocationLinks`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `MomentId` | TEXT |  | yes |  |  |
| `Pov` | TEXT |  |  |  |  |
| `LocationAssetId` | TEXT |  | yes |  |  |
| `ScenarioLocationId` | TEXT |  |  |  |  |
| `Origin` | TEXT |  | yes |  |  |
| `BackdropJson` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SceneMomentLocationLinks_LocationAsset`: `LocationAssetId`
- `UX_SceneMomentLocationLinks_MomentPov` (unique): `MomentId`, `Pov`

```sql
CREATE TABLE "SceneMomentLocationLinks" (
    MomentId TEXT NOT NULL CHECK (length(trim(MomentId)) > 0),
    Pov TEXT NULL COLLATE NOCASE CHECK (Pov IS NULL OR length(trim(Pov)) > 0),
    LocationAssetId TEXT NOT NULL CHECK (length(trim(LocationAssetId)) > 0),
    ScenarioLocationId TEXT NULL,
    Origin TEXT NOT NULL CHECK (length(trim(Origin)) > 0),
    BackdropJson TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `SceneMomentSets`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CatalogueId` | TEXT |  | yes |  |  |
| `BeatId` | TEXT |  | yes |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `BeatProductionPlanVersion` | INTEGER |  | yes |  |  |
| `Version` | INTEGER |  | yes |  |  |
| `Status` | TEXT |  | yes |  |  |
| `CurrentAttemptId` | TEXT |  |  |  |  |
| `RecommendedMomentId` | TEXT |  |  |  |  |
| `SchemaVersion` | INTEGER |  | yes |  |  |
| `PromptContractVersion` | TEXT |  | yes |  |  |
| `BeatSnapshotJson` | TEXT |  | yes |  |  |
| `TurnEvidenceSnapshotJson` | TEXT |  | yes |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `ExecutionSettingsJson` | TEXT |  | yes |  |  |
| `ErrorCode` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SceneMomentSets_Current`: `BeatProductionPlanId`, `Status`, `Version`

```sql
CREATE TABLE SceneMomentSets (
    Id TEXT PRIMARY KEY,
    CatalogueId TEXT NOT NULL,
    BeatId TEXT NOT NULL,
    BeatProductionPlanId TEXT NOT NULL,
    BeatProductionPlanVersion INTEGER NOT NULL,
    Version INTEGER NOT NULL,
    Status TEXT NOT NULL,
    CurrentAttemptId TEXT NULL,
    RecommendedMomentId TEXT NULL,
    SchemaVersion INTEGER NOT NULL,
    PromptContractVersion TEXT NOT NULL,
    BeatSnapshotJson TEXT NOT NULL,
    TurnEvidenceSnapshotJson TEXT NOT NULL,
    ModelIdentifier TEXT NULL,
    ProviderName TEXT NULL,
    ExecutionSettingsJson TEXT NOT NULL,
    ErrorCode TEXT NULL,
    ErrorMessage TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL,
    UNIQUE(BeatProductionPlanId, Version)
)
```

### `SceneMoments`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `MomentSetId` | TEXT | 1 | yes |  |  |
| `MomentId` | TEXT | 2 | yes |  |  |
| `ItemOrder` | INTEGER |  | yes |  |  |
| `Label` | TEXT |  | yes |  |  |
| `TemporalAnchor` | TEXT |  | yes |  |  |
| `FrozenState` | TEXT |  | yes |  |  |
| `VisibleAction` | TEXT |  | yes |  |  |
| `ParticipantSummaryJson` | TEXT |  | yes |  |  |
| `CompositionRationale` | TEXT |  | yes |  |  |
| `ProductionRolesJson` | TEXT |  | yes |  |  |
| `EvidenceInteractionIdsJson` | TEXT |  | yes |  |  |

Foreign keys:
- `MomentSetId` → `SceneMomentSets`(`Id`) (on update NO ACTION, on delete NO ACTION)

```sql
CREATE TABLE SceneMoments (
    MomentSetId TEXT NOT NULL,
    MomentId TEXT NOT NULL,
    ItemOrder INTEGER NOT NULL,
    Label TEXT NOT NULL,
    TemporalAnchor TEXT NOT NULL,
    FrozenState TEXT NOT NULL,
    VisibleAction TEXT NOT NULL,
    ParticipantSummaryJson TEXT NOT NULL,
    CompositionRationale TEXT NOT NULL,
    ProductionRolesJson TEXT NOT NULL,
    EvidenceInteractionIdsJson TEXT NOT NULL,
    PRIMARY KEY(MomentSetId, MomentId),
    UNIQUE(MomentSetId, ItemOrder),
    FOREIGN KEY(MomentSetId) REFERENCES SceneMomentSets(Id)
)
```

### `SceneVideoCoveragePlans`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `BeatProductionPlanId` | TEXT |  | yes |  |  |
| `ItemOrder` | INTEGER |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |

```sql
CREATE TABLE SceneVideoCoveragePlans (
    Id TEXT PRIMARY KEY, BeatProductionPlanId TEXT NOT NULL, ItemOrder INTEGER NOT NULL,
    Kind TEXT NOT NULL, PayloadJson TEXT NOT NULL, UNIQUE (BeatProductionPlanId, ItemOrder)
)
```

### `SceneVideos`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Title` | TEXT |  | yes |  |  |
| `SessionId` | TEXT |  |  |  |  |
| `InteractionId` | TEXT |  |  |  |  |
| `Status` | INTEGER |  | yes |  |  |
| `OriginKind` | INTEGER |  | yes |  |  |
| `OriginImageId` | TEXT |  |  |  |  |
| `OriginCoveragePlanId` | TEXT |  |  |  |  |
| `FileRelativePath` | TEXT |  |  |  |  |
| `NormalizedFileRelativePath` | TEXT |  |  |  |  |
| `PromptSnapshot` | TEXT |  | yes |  |  |
| `PromptManuallyEdited` | INTEGER |  | yes |  |  |
| `CompilerKey` | TEXT |  |  |  |  |
| `CompilerVersion` | TEXT |  |  |  |  |
| `SettingsJson` | TEXT |  | yes |  |  |
| `ReferencesJson` | TEXT |  |  |  |  |
| `LoraStackJson` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `RequestedModelId` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `Seed` | INTEGER |  | yes |  |  |
| `Width` | INTEGER |  | yes |  |  |
| `Height` | INTEGER |  | yes |  |  |
| `Length` | INTEGER |  | yes |  |  |
| `Steps` | INTEGER |  | yes |  |  |
| `Fps` | INTEGER |  | yes |  |  |
| `RefImageSize` | TEXT |  | yes |  |  |
| `JobId` | TEXT |  |  |  |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `VideoStreamPresent` | INTEGER |  |  |  |  |
| `AudioStreamPresent` | INTEGER |  |  |  |  |
| `MeasuredLoudnessLufs` | REAL |  |  |  |  |
| `LoudnessTargetLufs` | REAL |  |  |  |  |
| `MeasuredDurationSeconds` | REAL |  |  |  |  |
| `VerificationNotes` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `StartedUtc` | TEXT |  |  |  |  |
| `CompletedUtc` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `SourceVideoId` | TEXT |  |  |  |  |
| `ContinuationKind` | INTEGER |  |  |  |  |
| `GuideFrameIndex` | INTEGER |  |  |  |  |
| `SourceFrameRelativePath` | TEXT |  |  |  |  |
| `SourceFrameSha256` | TEXT |  |  |  |  |
| `DriftMetricsJson` | TEXT |  |  |  |  |

Indexes:
- `IX_SceneVideos_SourceVideo`: `SourceVideoId`
- `IX_SceneVideos_Session`: `SessionId`, `CreatedUtc`
- `IX_SceneVideos_Recent`: `CreatedUtc`

```sql
CREATE TABLE SceneVideos (
    Id TEXT PRIMARY KEY,
    Title TEXT NOT NULL,
    SessionId TEXT NULL,
    InteractionId TEXT NULL,
    Status INTEGER NOT NULL,
    OriginKind INTEGER NOT NULL,
    OriginImageId TEXT NULL,
    OriginCoveragePlanId TEXT NULL,
    FileRelativePath TEXT NULL,
    NormalizedFileRelativePath TEXT NULL,
    PromptSnapshot TEXT NOT NULL,
    PromptManuallyEdited INTEGER NOT NULL,
    CompilerKey TEXT NULL,
    CompilerVersion TEXT NULL,
    SettingsJson TEXT NOT NULL,
    ReferencesJson TEXT NULL,
    LoraStackJson TEXT NULL,
    ModelIdentifier TEXT NULL,
    RequestedModelId TEXT NULL,
    ProviderName TEXT NULL,
    Seed INTEGER NOT NULL,
    Width INTEGER NOT NULL,
    Height INTEGER NOT NULL,
    Length INTEGER NOT NULL,
    Steps INTEGER NOT NULL,
    Fps INTEGER NOT NULL,
    RefImageSize TEXT NOT NULL,
    JobId TEXT NULL,
    ErrorMessage TEXT NULL,
    VideoStreamPresent INTEGER NULL,
    AudioStreamPresent INTEGER NULL,
    MeasuredLoudnessLufs REAL NULL,
    LoudnessTargetLufs REAL NULL,
    MeasuredDurationSeconds REAL NULL,
    VerificationNotes TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    StartedUtc TEXT NULL,
    CompletedUtc TEXT NULL,
    UpdatedUtc TEXT NOT NULL
, SourceVideoId TEXT NULL, ContinuationKind INTEGER NULL, GuideFrameIndex INTEGER NULL, SourceFrameRelativePath TEXT NULL, SourceFrameSha256 TEXT NULL, DriftMetricsJson TEXT NULL)
```

### `Sessions`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionType` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `SchemaVersion` | TEXT |  | yes | 'v1' |  |
| `AdaptiveStateJson` | TEXT |  |  |  |  |
| `MaxMilestonesToInject` | INTEGER |  |  |  |  |
| `MaxArcCompletionsToInject` | INTEGER |  |  |  |  |
| `MaxEncounterCompletionsToInject` | INTEGER |  |  |  |  |
| `MaxPromptChars` | INTEGER |  |  |  |  |
| `ContextWindowTurns` | INTEGER |  |  |  |  |
| `ScenarioCompressionTurnThreshold` | INTEGER |  |  |  |  |
| `HistoryFullDetailTurnBand` | INTEGER |  |  |  |  |
| `HistoryNarrativeOnlyTurnBand` | INTEGER |  |  |  |  |
| `SessionMemoryLongTermTurnThreshold` | INTEGER |  |  |  |  |

```sql
CREATE TABLE Sessions (
    Id TEXT PRIMARY KEY,
    SessionType TEXT NOT NULL,
    Name TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, SchemaVersion TEXT NOT NULL DEFAULT 'v1', AdaptiveStateJson TEXT NULL, MaxMilestonesToInject INTEGER NULL, MaxArcCompletionsToInject INTEGER NULL, MaxEncounterCompletionsToInject INTEGER NULL, MaxPromptChars INTEGER NULL, ContextWindowTurns INTEGER NULL, ScenarioCompressionTurnThreshold INTEGER NULL, HistoryFullDetailTurnBand INTEGER NULL, HistoryNarrativeOnlyTurnBand INTEGER NULL, SessionMemoryLongTermTurnThreshold INTEGER NULL)
```

### `SpatialAnchors`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PlanId` | TEXT |  | yes |  |  |
| `OwnerNodeId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `X` | REAL |  | yes |  |  |
| `Y` | REAL |  | yes |  |  |
| `Facing` | TEXT |  |  |  |  |
| `Width` | REAL |  |  |  |  |
| `Depth` | REAL |  |  |  |  |
| `Notes` | TEXT |  |  |  |  |

Indexes:
- `IX_SpatialAnchors_Owner`: `OwnerNodeId`

```sql
CREATE TABLE SpatialAnchors (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, OwnerNodeId TEXT NOT NULL, Name TEXT NOT NULL,
    Kind TEXT NOT NULL, X REAL NOT NULL, Y REAL NOT NULL, Facing TEXT NULL,
    Width REAL NULL, Depth REAL NULL, Notes TEXT NULL)
```

### `SpatialExteriorZones`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PlanId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Kind` | TEXT |  |  |  |  |
| `BoundsJson` | TEXT |  |  |  |  |
| `Notes` | TEXT |  |  |  |  |

```sql
CREATE TABLE SpatialExteriorZones (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
    Kind TEXT NULL, BoundsJson TEXT NULL, Notes TEXT NULL)
```

### `SpatialOpenings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PlanId` | TEXT |  | yes |  |  |
| `RoomId` | TEXT |  | yes |  |  |
| `WallSide` | TEXT |  | yes |  |  |
| `AlongStart` | REAL |  | yes |  |  |
| `AlongEnd` | REAL |  | yes |  |  |
| `Kind` | TEXT |  | yes |  |  |
| `ConnectsNodeId` | TEXT |  |  |  |  |
| `SillHeight` | REAL |  |  |  |  |
| `HeadHeight` | REAL |  |  |  |  |
| `Notes` | TEXT |  |  |  |  |

Indexes:
- `IX_SpatialOpenings_Connects`: `ConnectsNodeId`
- `IX_SpatialOpenings_Room`: `RoomId`

```sql
CREATE TABLE SpatialOpenings (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, RoomId TEXT NOT NULL, WallSide TEXT NOT NULL,
    AlongStart REAL NOT NULL, AlongEnd REAL NOT NULL, Kind TEXT NOT NULL, ConnectsNodeId TEXT NULL,
    SillHeight REAL NULL, HeadHeight REAL NULL, Notes TEXT NULL)
```

### `SpatialPathStops`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PathId` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes |  |  |
| `VantageId` | TEXT |  |  |  |  |
| `Notes` | TEXT |  |  |  |  |

Indexes:
- `IX_SpatialPathStops_Path`: `PathId`, `SortOrder`

```sql
CREATE TABLE SpatialPathStops (
    Id TEXT PRIMARY KEY, PathId TEXT NOT NULL, SortOrder INTEGER NOT NULL,
    VantageId TEXT NULL, Notes TEXT NULL)
```

### `SpatialPaths`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PlanId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `FromZoneId` | TEXT |  |  |  |  |
| `ToNodeId` | TEXT |  |  |  |  |
| `Notes` | TEXT |  |  |  |  |

```sql
CREATE TABLE SpatialPaths (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
    FromZoneId TEXT NULL, ToNodeId TEXT NULL, Notes TEXT NULL)
```

### `SpatialPlans`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `WorldNodeId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Units` | TEXT |  | yes | 'normalized' |  |
| `ScaleMetersPerUnit` | REAL |  |  |  |  |
| `Version` | INTEGER |  | yes | 1 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE SpatialPlans (
    Id TEXT PRIMARY KEY, WorldNodeId TEXT NOT NULL, Name TEXT NOT NULL,
    Units TEXT NOT NULL DEFAULT 'normalized', ScaleMetersPerUnit REAL NULL,
    Version INTEGER NOT NULL DEFAULT 1, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL)
```

### `SpatialRooms`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PlanId` | TEXT |  | yes |  |  |
| `LocationNodeId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `X0` | REAL |  | yes |  |  |
| `Y0` | REAL |  | yes |  |  |
| `X1` | REAL |  | yes |  |  |
| `Y1` | REAL |  | yes |  |  |
| `Notes` | TEXT |  |  |  |  |

Indexes:
- `IX_SpatialRooms_Plan`: `PlanId`
- `UX_SpatialRooms_LocationNode` (unique): `LocationNodeId`

```sql
CREATE TABLE SpatialRooms (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, LocationNodeId TEXT NOT NULL, Name TEXT NOT NULL,
    X0 REAL NOT NULL, Y0 REAL NOT NULL, X1 REAL NOT NULL, Y1 REAL NOT NULL, Notes TEXT NULL)
```

### `SpatialVantages`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `PlanId` | TEXT |  | yes |  |  |
| `LocationNodeId` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `AnchorId` | TEXT |  | yes |  |  |
| `Facing` | TEXT |  | yes |  |  |
| `HalfAngleDeg` | REAL |  |  |  |  |
| `InFrameJson` | TEXT |  | yes | '[]' |  |
| `BehindCameraJson` | TEXT |  | yes | '[]' |  |
| `OffFrameJson` | TEXT |  | yes | '[]' |  |
| `ViewContext` | TEXT |  |  |  |  |
| `ImagePrompt` | TEXT |  |  |  |  |
| `IsPrimary` | INTEGER |  | yes | 0 |  |
| `Provisional` | INTEGER |  | yes | 0 |  |
| `SortOrder` | INTEGER |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SpatialVantages_Node`: `LocationNodeId`
- `UX_SpatialVantages_Primary` (unique, partial): `LocationNodeId`
- `UX_SpatialVantages_NodeName` (unique): `LocationNodeId`, `Name`

```sql
CREATE TABLE SpatialVantages (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, LocationNodeId TEXT NOT NULL, Name TEXT NOT NULL,
    AnchorId TEXT NOT NULL, Facing TEXT NOT NULL, HalfAngleDeg REAL NULL,
    InFrameJson TEXT NOT NULL DEFAULT '[]', BehindCameraJson TEXT NOT NULL DEFAULT '[]',
    OffFrameJson TEXT NOT NULL DEFAULT '[]', ViewContext TEXT NULL, ImagePrompt TEXT NULL,
    IsPrimary INTEGER NOT NULL DEFAULT 0, Provisional INTEGER NOT NULL DEFAULT 0,
    SortOrder INTEGER NULL, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL)
```

### `StatResistanceProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `TargetStatName` | TEXT |  | yes | 'Loyalty' |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |
| `ThresholdsJson` | TEXT |  | yes | '[]' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_StatResistanceProfiles_Name`: `Name`

```sql
CREATE TABLE StatResistanceProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    TargetStatName TEXT NOT NULL DEFAULT 'Loyalty',
    IsDefault INTEGER NOT NULL DEFAULT 0,
    ThresholdsJson TEXT NOT NULL DEFAULT '[]',
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `StatWillingnessProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `TargetStatName` | TEXT |  | yes |  |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |
| `ThresholdsJson` | TEXT |  | yes | '[]' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_StatWillingnessProfiles_Name`: `Name`

```sql
CREATE TABLE StatWillingnessProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    TargetStatName TEXT NOT NULL,
    IsDefault INTEGER NOT NULL DEFAULT 0,
    ThresholdsJson TEXT NOT NULL DEFAULT '[]',
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `SteeringGenerationRecords`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `SessionId` | TEXT |  | yes |  |  |
| `GenerationPrompt` | TEXT |  | yes |  |  |
| `GenerationResponse` | TEXT |  | yes |  |  |
| `ParsedOptionsJson` | TEXT |  |  |  |  |
| `CharacterSnapshotJson` | TEXT |  |  |  |  |
| `ActiveThemeId` | TEXT |  |  |  |  |
| `ActiveThemeLabel` | TEXT |  |  |  |  |
| `Phase` | TEXT |  |  |  |  |
| `ModelIdentifier` | TEXT |  |  |  |  |
| `ProviderName` | TEXT |  |  |  |  |
| `Temperature` | REAL |  |  |  |  |
| `TopP` | REAL |  |  |  |  |
| `MaxTokens` | INTEGER |  |  |  |  |
| `Succeeded` | INTEGER |  | yes | 1 |  |
| `ErrorMessage` | TEXT |  |  |  |  |
| `SelectedDirectiveSummary` | TEXT |  |  |  |  |
| `StagedInteractionId` | TEXT |  |  |  |  |
| `ContinuationInteractionId` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_SteeringGenerationRecords_Session`: `SessionId`, `CreatedUtc`

```sql
CREATE TABLE SteeringGenerationRecords (
    Id TEXT PRIMARY KEY,
    SessionId TEXT NOT NULL,
    GenerationPrompt TEXT NOT NULL,
    GenerationResponse TEXT NOT NULL,
    ParsedOptionsJson TEXT NULL,
    CharacterSnapshotJson TEXT NULL,
    ActiveThemeId TEXT NULL,
    ActiveThemeLabel TEXT NULL,
    Phase TEXT NULL,
    ModelIdentifier TEXT NULL,
    ProviderName TEXT NULL,
    Temperature REAL NULL,
    TopP REAL NULL,
    MaxTokens INTEGER NULL,
    Succeeded INTEGER NOT NULL DEFAULT 1,
    ErrorMessage TEXT NULL,
    SelectedDirectiveSummary TEXT NULL,
    StagedInteractionId TEXT NULL,
    ContinuationInteractionId TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `StoryAnalyses`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ParsedStoryId` | TEXT |  | yes |  |  |
| `CharactersJson` | TEXT |  |  |  |  |
| `ThemesJson` | TEXT |  |  |  |  |
| `PlotStructureJson` | TEXT |  |  |  |  |
| `WritingStyleJson` | TEXT |  |  |  |  |
| `GeneratedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `ParsedStoryId` → `ParsedStories`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_StoryAnalyses_ParsedStoryId`: `ParsedStoryId`

```sql
CREATE TABLE StoryAnalyses (
    Id TEXT PRIMARY KEY,
    ParsedStoryId TEXT NOT NULL UNIQUE,
    CharactersJson TEXT NULL,
    ThemesJson TEXT NULL,
    PlotStructureJson TEXT NULL,
    WritingStyleJson TEXT NULL,
    GeneratedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    FOREIGN KEY (ParsedStoryId) REFERENCES ParsedStories(Id) ON DELETE CASCADE
)
```

### `StoryCollectionMembers`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `CollectionId` | TEXT |  | yes |  |  |
| `ParsedStoryId` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `AddedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `ParsedStoryId` → `ParsedStories`(`Id`) (on update NO ACTION, on delete CASCADE)
- `CollectionId` → `StoryCollections`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_StoryCollectionMembers_ParsedStoryId`: `ParsedStoryId`
- `IX_StoryCollectionMembers_CollectionId`: `CollectionId`

```sql
CREATE TABLE StoryCollectionMembers (
    Id TEXT PRIMARY KEY,
    CollectionId TEXT NOT NULL,
    ParsedStoryId TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    AddedUtc TEXT NOT NULL,
    FOREIGN KEY (CollectionId) REFERENCES StoryCollections(Id) ON DELETE CASCADE,
    FOREIGN KEY (ParsedStoryId) REFERENCES ParsedStories(Id) ON DELETE CASCADE,
    UNIQUE(CollectionId, ParsedStoryId)
)
```

### `StoryCollections`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  |  |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_StoryCollections_Name`: `Name`

```sql
CREATE TABLE StoryCollections (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `StoryRankings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ParsedStoryId` | TEXT |  | yes |  |  |
| `ProfileId` | TEXT |  | yes | '' |  |
| `ThemeSnapshotJson` | TEXT |  | yes |  |  |
| `ThemeDetectionsJson` | TEXT |  | yes |  |  |
| `Score` | REAL |  | yes |  |  |
| `IsDisqualified` | INTEGER |  | yes | 0 |  |
| `GeneratedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ThemeVerificationStatusJson` | TEXT |  | yes | '{}' |  |

Foreign keys:
- `ParsedStoryId` → `ParsedStories`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_StoryRankings_Score`: `Score`
- `IX_StoryRankings_ParsedStoryId`: `ParsedStoryId`

```sql
CREATE TABLE StoryRankings (
    Id TEXT PRIMARY KEY,
    ParsedStoryId TEXT NOT NULL,
    ProfileId TEXT NOT NULL DEFAULT '',
    ThemeSnapshotJson TEXT NOT NULL,
    ThemeDetectionsJson TEXT NOT NULL,
    Score REAL NOT NULL,
    IsDisqualified INTEGER NOT NULL DEFAULT 0,
    GeneratedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL, ThemeVerificationStatusJson TEXT NOT NULL DEFAULT '{}',
    FOREIGN KEY (ParsedStoryId) REFERENCES ParsedStories(Id) ON DELETE CASCADE,
    UNIQUE(ParsedStoryId, ProfileId)
)
```

### `StorySummaries`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ParsedStoryId` | TEXT |  | yes |  |  |
| `SummaryText` | TEXT |  | yes |  |  |
| `GeneratedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `ParsedStoryId` → `ParsedStories`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_StorySummaries_ParsedStoryId`: `ParsedStoryId`

```sql
CREATE TABLE StorySummaries (
    Id TEXT PRIMARY KEY,
    ParsedStoryId TEXT NOT NULL UNIQUE,
    SummaryText TEXT NOT NULL,
    GeneratedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    FOREIGN KEY (ParsedStoryId) REFERENCES ParsedStories(Id) ON DELETE CASCADE
)
```

### `StyleProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `Example` | TEXT |  | yes |  |  |
| `RuleOfThumb` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ThemeAffinities` | TEXT |  | yes | '{}' |  |
| `EscalatingThemeIds` | TEXT |  | yes | '[]' |  |
| `StatBias` | TEXT |  | yes | '{}' |  |
| `ImmersionDirective` | TEXT |  | yes | '' |  |
| `ActionDirective` | TEXT |  | yes | '' |  |
| `WordTargetMin` | INTEGER |  | yes | 0 |  |
| `WordTargetMax` | INTEGER |  | yes | 0 |  |
| `NarrativeWordTargetMin` | INTEGER |  | yes | 0 |  |
| `NarrativeWordTargetMax` | INTEGER |  | yes | 0 |  |

```sql
CREATE TABLE StyleProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Example TEXT NOT NULL,
    RuleOfThumb TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, ThemeAffinities TEXT NOT NULL DEFAULT '{}', EscalatingThemeIds TEXT NOT NULL DEFAULT '[]', StatBias TEXT NOT NULL DEFAULT '{}', ImmersionDirective TEXT NOT NULL DEFAULT '', ActionDirective TEXT NOT NULL DEFAULT '', WordTargetMin INTEGER NOT NULL DEFAULT 0, WordTargetMax INTEGER NOT NULL DEFAULT 0, NarrativeWordTargetMin INTEGER NOT NULL DEFAULT 0, NarrativeWordTargetMax INTEGER NOT NULL DEFAULT 0)
```

### `Templates`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `TemplateType` | TEXT |  | yes |  |  |
| `Name` | TEXT |  | yes |  |  |
| `PayloadJson` | TEXT |  | yes |  |  |
| `ImagePath` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE Templates (
    Id TEXT PRIMARY KEY,
    TemplateType TEXT NOT NULL,
    Name TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    ImagePath TEXT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ThemeCatalog`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Label` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `Keywords` | TEXT |  | yes | '[]' |  |
| `Weight` | INTEGER |  | yes | 1 |  |
| `Category` | TEXT |  | yes | '' |  |
| `StatAffinities` | TEXT |  | yes | '{}' |  |
| `IsEnabled` | INTEGER |  | yes | 1 |  |
| `IsBuiltIn` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `ScenarioFitRules` | TEXT |  | yes | '' |  |

```sql
CREATE TABLE ThemeCatalog (
    Id TEXT PRIMARY KEY,
    Label TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Keywords TEXT NOT NULL DEFAULT '[]',
    Weight INTEGER NOT NULL DEFAULT 1,
    Category TEXT NOT NULL DEFAULT '',
    StatAffinities TEXT NOT NULL DEFAULT '{}',
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    IsBuiltIn INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, ScenarioFitRules TEXT NOT NULL DEFAULT '')
```

### `ThemePreferences`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ProfileId` | TEXT |  | yes | '' |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes | '' |  |
| `Tier` | TEXT |  | yes | 'Neutral' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `CatalogId` | TEXT |  | yes | '' |  |

```sql
CREATE TABLE ThemePreferences (
    Id TEXT PRIMARY KEY,
    ProfileId TEXT NOT NULL DEFAULT '',
    Name TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Tier TEXT NOT NULL DEFAULT 'Neutral',
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, CatalogId TEXT NOT NULL DEFAULT '')
```

### `ThemeProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `IsDefault` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

```sql
CREATE TABLE ThemeProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    IsDefault INTEGER NOT NULL DEFAULT 0,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
)
```

### `ToneProfiles`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `Name` | TEXT |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `Intensity` | TEXT |  | yes |  |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |
| `BuildUpPhaseOffset` | INTEGER |  | yes | 0 |  |
| `CommittedPhaseOffset` | INTEGER |  | yes | 0 |  |
| `ApproachingPhaseOffset` | INTEGER |  | yes | 1 |  |
| `ClimaxPhaseOffset` | INTEGER |  | yes | 2 |  |
| `ResetPhaseOffset` | INTEGER |  | yes | -1 |  |
| `SceneDirective` | TEXT |  | yes | '' |  |
| `ProseStyleDirective` | TEXT |  | yes | '' |  |
| `VoiceDirective` | TEXT |  | yes | '' |  |
| `ToneDirective` | TEXT |  | yes | '' |  |
| `FocusDirective` | TEXT |  | yes | '' |  |
| `HeatLevelDirective` | TEXT |  | yes | '' |  |

Indexes:
- `IX_ToneProfiles_Name`: `Name`

```sql
CREATE TABLE ToneProfiles (
    Id TEXT PRIMARY KEY,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Intensity TEXT NOT NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
, BuildUpPhaseOffset INTEGER NOT NULL DEFAULT 0, CommittedPhaseOffset INTEGER NOT NULL DEFAULT 0, ApproachingPhaseOffset INTEGER NOT NULL DEFAULT 1, ClimaxPhaseOffset INTEGER NOT NULL DEFAULT 2, ResetPhaseOffset INTEGER NOT NULL DEFAULT -1, SceneDirective TEXT NOT NULL DEFAULT '', ProseStyleDirective TEXT NOT NULL DEFAULT '', VoiceDirective TEXT NOT NULL DEFAULT '', ToneDirective TEXT NOT NULL DEFAULT '', FocusDirective TEXT NOT NULL DEFAULT '', HeatLevelDirective TEXT NOT NULL DEFAULT '')
```

### `UserStoryRatings`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `ParsedStoryId` | TEXT |  | yes |  |  |
| `Stars` | INTEGER |  | yes |  |  |
| `Comment` | TEXT |  | yes | '' |  |
| `CreatedUtc` | TEXT |  | yes |  |  |
| `UpdatedUtc` | TEXT |  | yes |  |  |

Foreign keys:
- `ParsedStoryId` → `ParsedStories`(`Id`) (on update NO ACTION, on delete CASCADE)

Indexes:
- `IX_UserStoryRatings_ParsedStoryId`: `ParsedStoryId`

```sql
CREATE TABLE UserStoryRatings (
    Id TEXT PRIMARY KEY,
    ParsedStoryId TEXT NOT NULL UNIQUE,
    Stars INTEGER NOT NULL CHECK(Stars >= 1 AND Stars <= 5),
    Comment TEXT NOT NULL DEFAULT '',
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL,
    FOREIGN KEY (ParsedStoryId) REFERENCES ParsedStories(Id) ON DELETE CASCADE
)
```

### `WardrobeLeanRules`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 |  |  |  |
| `TargetRole` | TEXT |  | yes |  |  |
| `StatName` | TEXT |  | yes |  |  |
| `Comparison` | TEXT |  | yes |  |  |
| `Threshold` | INTEGER |  | yes |  |  |
| `PreferHints` | INTEGER |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes | 0 |  |
| `CreatedUtc` | TEXT |  | yes |  |  |

Indexes:
- `IX_WardrobeLeanRules_Role`: `TargetRole`, `SortOrder`

```sql
CREATE TABLE WardrobeLeanRules (
    Id          TEXT PRIMARY KEY,
    TargetRole  TEXT NOT NULL,
    StatName    TEXT NOT NULL,
    Comparison  TEXT NOT NULL,
    Threshold   INTEGER NOT NULL CHECK (Threshold BETWEEN 0 AND 100),
    PreferHints INTEGER NOT NULL,
    SortOrder   INTEGER NOT NULL DEFAULT 0,
    CreatedUtc  TEXT NOT NULL
)
```

### `_RPThemeSemanticEventMappingsBackup`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT | 1 | yes |  |  |
| `ThemeId` | TEXT |  | yes |  |  |
| `EventId` | TEXT |  | yes |  |  |
| `Direction` | TEXT |  | yes |  |  |
| `Delta` | REAL |  | yes |  |  |
| `ConfidenceMin` | REAL |  | yes |  |  |
| `ConfidenceMax` | REAL |  | yes |  |  |
| `ReasonCode` | TEXT |  | yes |  |  |
| `AttributionKey` | TEXT |  | yes |  |  |
| `SortOrder` | INTEGER |  | yes |  |  |
| `Description` | TEXT |  | yes |  |  |
| `BackedUpUtc` | TEXT |  | yes |  |  |
| `BackupReason` | TEXT |  | yes |  |  |

```sql
CREATE TABLE _RPThemeSemanticEventMappingsBackup (
    Id             TEXT    NOT NULL,
    ThemeId        TEXT    NOT NULL,
    EventId        TEXT    NOT NULL,
    Direction      TEXT    NOT NULL,
    Delta          REAL    NOT NULL,
    ConfidenceMin  REAL    NOT NULL,
    ConfidenceMax  REAL    NOT NULL,
    ReasonCode     TEXT    NOT NULL,
    AttributionKey TEXT    NOT NULL,
    SortOrder      INTEGER NOT NULL,
    Description    TEXT    NOT NULL,
    BackedUpUtc    TEXT    NOT NULL,
    BackupReason   TEXT    NOT NULL,
    PRIMARY KEY (Id)
)
```

### `_ScenarioBackup`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT |  |  |  |  |
| `Name` | TEXT |  |  |  |  |
| `PayloadJson` | TEXT |  |  |  |  |
| `UpdatedUtc` | TEXT |  |  |  |  |

```sql
CREATE TABLE _ScenarioBackup(
  Id TEXT,
  Name TEXT,
  PayloadJson TEXT,
  UpdatedUtc TEXT
)
```

### `_backup_FunctionModelDefaults_SceneImagePreprocessor`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `Id` | TEXT |  |  |  |  |
| `FunctionName` | TEXT |  |  |  |  |
| `ModelId` | TEXT |  |  |  |  |
| `Temperature` | REAL |  |  |  |  |
| `TopP` | REAL |  |  |  |  |
| `MaxTokens` | INT |  |  |  |  |
| `UpdatedUtc` | TEXT |  |  |  |  |
| `MaxConcurrentJobs` | INT |  |  |  |  |
| `ThinkingMode` | INT |  |  |  |  |

```sql
CREATE TABLE _backup_FunctionModelDefaults_SceneImagePreprocessor(
  Id TEXT,
  FunctionName TEXT,
  ModelId TEXT,
  Temperature REAL,
  TopP REAL,
  MaxTokens INT,
  UpdatedUtc TEXT,
  MaxConcurrentJobs INT,
  ThinkingMode INT
)
```

### `sqlite_sequence`

| Column | Type | PK | Not null | Default | Notes |
|---|---|---|---|---|---|
| `name` |  |  |  |  |  |
| `seq` |  |  |  |  |  |

```sql
CREATE TABLE sqlite_sequence(name,seq)
```

