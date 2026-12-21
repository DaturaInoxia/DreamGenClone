# B-170 Slice S0 - Legacy Fallback Debt (B-176)

> Generated 2026-11-03 by the B-176 fallback scanner (rules F1-F6 in `SLICE-S0.md` section 4.2) over the
> legacy RP scope (five `RolePlay/` directories minus `RolePlay/Drama/` and the media-pipeline exclusions).
> The guard test `RolePlayNoFallbackGuardTests` requires this file to match a live scan exactly.

## Overview

- baselineCount (entries): **900**
- exclusions: **445** media-pipeline files
- category `infrastructure`: 479
- category `behavior`: 350
- category `display`: 71

## Counts per file x category

| File | behavior | display | infrastructure | total |
|---|---|---|---|---|
| DreamGenClone.Application/RolePlay/CharacterStatProfileAccessor.cs | 0 | 1 | 1 | 2 |
| DreamGenClone.Application/RolePlay/CharacterStatProfileV2Accessor.cs | 0 | 1 | 1 | 2 |
| DreamGenClone.Application/RolePlay/RolePlayDerivedFormulaEvaluator.cs | 2 | 0 | 0 | 2 |
| DreamGenClone.Application/RolePlay/RPThemeFitRulesConverter.cs | 5 | 1 | 1 | 7 |
| DreamGenClone.Application/RolePlay/SteeringGenerationContracts.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Application/RolePlay/StoryPresentationImportService.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Application/RolePlay/WifeWillingnessCalculator.cs | 3 | 0 | 0 | 3 |
| DreamGenClone.Application/RolePlay/WillingnessSteerGapResolver.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Domain/RolePlay/EncounterSummaryRecord.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Domain/RolePlay/PromptSuiteManifest.cs | 0 | 0 | 9 | 9 |
| DreamGenClone.Domain/RolePlay/SceneBlockingResolver.cs | 0 | 0 | 2 | 2 |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | 10 | 0 | 1 | 11 |
| DreamGenClone.Infrastructure/RolePlay/ClimaxBeatRepository.cs | 0 | 0 | 3 | 3 |
| DreamGenClone.Infrastructure/RolePlay/ConceptInjectionService.cs | 3 | 0 | 0 | 3 |
| DreamGenClone.Infrastructure/RolePlay/DecisionPointService.cs | 4 | 0 | 8 | 12 |
| DreamGenClone.Infrastructure/RolePlay/EncounterSummaryService.cs | 0 | 2 | 1 | 3 |
| DreamGenClone.Infrastructure/RolePlay/NarrativeGateProfileService.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Infrastructure/RolePlay/RolePlayDiagnosticsService.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Infrastructure/RolePlay/RolePlaySessionCompatibilityService.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | 15 | 1 | 46 | 62 |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | 32 | 7 | 114 | 153 |
| DreamGenClone.Infrastructure/RolePlay/ScenarioEligibilityService.cs | 4 | 0 | 0 | 4 |
| DreamGenClone.Infrastructure/RolePlay/ScenarioGuidanceGenerator.cs | 5 | 0 | 4 | 9 |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | 29 | 1 | 2 | 32 |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | 6 | 0 | 3 | 9 |
| DreamGenClone.Infrastructure/RolePlay/SemanticInteractionAnalysisRepository.cs | 0 | 0 | 7 | 7 |
| DreamGenClone.Infrastructure/RolePlay/ThemeMachineEvaluator.cs | 2 | 0 | 1 | 3 |
| DreamGenClone.Web/Application/RolePlay/ActorSelectionService.cs | 0 | 2 | 8 | 10 |
| DreamGenClone.Web/Application/RolePlay/ContinuationMarkerCatalog.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/ContinuationOverrideResolver.cs | 0 | 0 | 10 | 10 |
| DreamGenClone.Web/Application/RolePlay/Editing/MultiAngleCameraInstructionComposer.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Web/Application/RolePlay/Editing/SourceReferenceProvenance.cs | 0 | 0 | 3 | 3 |
| DreamGenClone.Web/Application/RolePlay/EncounterSummaryJobHandler.cs | 2 | 1 | 5 | 8 |
| DreamGenClone.Web/Application/RolePlay/Evaluation/Gates/RegionContainmentGate.cs | 2 | 0 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/InteractionCommandService.cs | 3 | 0 | 3 | 6 |
| DreamGenClone.Web/Application/RolePlay/InteractionRetryService.cs | 0 | 0 | 9 | 9 |
| DreamGenClone.Web/Application/RolePlay/IntimateBehavioralTextBuilder.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/LocationActorContext.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Web/Application/RolePlay/LocationAnchorPromptBuilder.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Web/Application/RolePlay/LocationDetectionJobHandler.cs | 1 | 4 | 5 | 10 |
| DreamGenClone.Web/Application/RolePlay/LocationDetectionService.cs | 0 | 2 | 7 | 9 |
| DreamGenClone.Web/Application/RolePlay/PhysicalAttributesFormatter.cs | 3 | 0 | 0 | 3 |
| DreamGenClone.Web/Application/RolePlay/ProductionReconciliationService.cs | 1 | 1 | 5 | 7 |
| DreamGenClone.Web/Application/RolePlay/ProductionWorkloadService.cs | 0 | 0 | 2 | 2 |
| DreamGenClone.Web/Application/RolePlay/Prompts/ActorProfileResolver.cs | 1 | 0 | 1 | 2 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ActorAssignmentSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/BehavioralFramesSlot.cs | 3 | 0 | 0 | 3 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CharacterDataSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ContinuationOverrideSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/FinalInstructionSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/IntensityPacingSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/InteractionHistorySlot.cs | 2 | 2 | 0 | 4 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/PinnedContextSlot.cs | 1 | 1 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ScenarioContextSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ScenarioGuidanceSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SceneAnchorSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SceneContinuityAnchorSlot.cs | 1 | 1 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SceneLocationLockSlot.cs | 1 | 1 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SessionMemorySlot.cs | 2 | 0 | 3 | 5 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/StagedDirectionsSlot.cs | 1 | 2 | 1 | 4 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SystemPrimerSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ThemeContractSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/TurnContextSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/UserDirectionSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/WorldStateSlot.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/WritingStyleSlot.cs | 2 | 0 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/PromptTextTruncation.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Web/Application/RolePlay/RenderTagBuilder.cs | 0 | 0 | 3 | 3 |
| DreamGenClone.Web/Application/RolePlay/ReviewDeckShared.cs | 0 | 2 | 3 | 5 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | 67 | 11 | 23 | 101 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAssistantPrompts.cs | 5 | 0 | 0 | 5 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAutoCompleteService.cs | 0 | 0 | 3 | 3 |
| DreamGenClone.Web/Application/RolePlay/RolePlayCharacterStateMutator.cs | 1 | 0 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | 10 | 4 | 25 | 39 |
| DreamGenClone.Web/Application/RolePlay/RolePlayDebugEventService.cs | 2 | 0 | 10 | 12 |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | 95 | 17 | 92 | 204 |
| DreamGenClone.Web/Application/RolePlay/RolePlayIdentityOptionsService.cs | 0 | 1 | 0 | 1 |
| DreamGenClone.Web/Application/RolePlay/RolePlayStyleResolver.cs | 2 | 0 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/RolePlaySubmissionTracker.cs | 0 | 1 | 2 | 3 |
| DreamGenClone.Web/Application/RolePlay/SceneBlockingBuilder.cs | 0 | 0 | 1 | 1 |
| DreamGenClone.Web/Application/RolePlay/SceneBlockingJson.cs | 0 | 0 | 5 | 5 |
| DreamGenClone.Web/Application/RolePlay/SceneDirectionResolver.cs | 0 | 2 | 0 | 2 |
| DreamGenClone.Web/Application/RolePlay/ScenePromptOverridesApplier.cs | 0 | 0 | 6 | 6 |
| DreamGenClone.Web/Application/RolePlay/SemanticEventInferenceService.cs | 0 | 0 | 12 | 12 |
| DreamGenClone.Web/Application/RolePlay/SemanticInteractionAnalysisJobHandler.cs | 3 | 1 | 8 | 12 |
| DreamGenClone.Web/Application/RolePlay/SteerGenerationJobHandler.cs | 3 | 1 | 5 | 9 |
| DreamGenClone.Web/Domain/RolePlay/RolePlayRunningSubmission.cs | 0 | 0 | 4 | 4 |
| DreamGenClone.Web/Domain/RolePlay/RolePlaySessionExtensions.cs | 0 | 0 | 1 | 1 |

## Behavior list (with notes)

| File | Rule | Text | Note |
|---|---|---|---|
| DreamGenClone.Application/RolePlay/RolePlayDerivedFormulaEvaluator.cs | F5 | => Math.Clamp(Math.Round(value, 4, MidpointRounding.AwayFromZero), 0.0, 150.0); | F5: => Math.Clamp(Math.Round(value, 4, MidpointRounding.AwayFromZero), 0.0, 150.0); |
| DreamGenClone.Application/RolePlay/RolePlayDerivedFormulaEvaluator.cs | F6 | return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; | F6: return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; |
| DreamGenClone.Application/RolePlay/RPThemeFitRulesConverter.cs | F5 | var clampedThreshold = Math.Clamp(threshold, 0.0, 100.0); | F5: var clampedThreshold = Math.Clamp(threshold, 0.0, 100.0); |
| DreamGenClone.Application/RolePlay/RPThemeFitRulesConverter.cs | F5 | var clampedPenalty = Math.Clamp(penaltyWeight, 0.0, 10.0); | F5: var clampedPenalty = Math.Clamp(penaltyWeight, 0.0, 10.0); |
| DreamGenClone.Application/RolePlay/RPThemeFitRulesConverter.cs | F5 | MaximumValue = Math.Max(0.0, clampedThreshold - 1.0), | F5: MaximumValue = Math.Max(0.0, clampedThreshold - 1.0), |
| DreamGenClone.Application/RolePlay/RPThemeFitRulesConverter.cs | F5 | MinimumValue = Math.Min(100.0, clampedThreshold + 1.0), | F5: MinimumValue = Math.Min(100.0, clampedThreshold + 1.0), |
| DreamGenClone.Application/RolePlay/RPThemeFitRulesConverter.cs | F5 | rules.CharacterRoleWeights[roleName] = Math.Clamp(fitRule.RoleWeight, 0.1, 10.0); | F5: rules.CharacterRoleWeights[roleName] = Math.Clamp(fitRule.RoleWeight, 0.1, 10.0) |
| DreamGenClone.Application/RolePlay/WifeWillingnessCalculator.cs | F6 | return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; | F6: return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; |
| DreamGenClone.Application/RolePlay/WifeWillingnessCalculator.cs | F5 | return (int)Math.Clamp(Math.Round(score, MidpointRounding.AwayFromZero), 0, 100); | F5: return (int)Math.Clamp(Math.Round(score, MidpointRounding.AwayFromZero), 0, 100) |
| DreamGenClone.Application/RolePlay/WifeWillingnessCalculator.cs | F5 | => Math.Clamp(Math.Min(desire, willingness), 0, 100); | F5: => Math.Clamp(Math.Min(desire, willingness), 0, 100); |
| DreamGenClone.Application/RolePlay/WillingnessSteerGapResolver.cs | F6 | return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; | F6: return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | var denominator = Math.Max(scaleMax - threshold.MaximumValue.Value, 1.0); | F5: var denominator = Math.Max(scaleMax - threshold.MaximumValue.Value, 1.0); |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | var bonusCap = 0.20 * Math.Max(penaltyWeight, 0.25); | F5: var bonusCap = 0.20 * Math.Max(penaltyWeight, 0.25); |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | var denominator = Math.Max(threshold.MinimumValue.Value - scaleMin, 1.0); | F5: var denominator = Math.Max(threshold.MinimumValue.Value - scaleMin, 1.0); |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | var penaltyWeight = Math.Max(threshold.PenaltyWeight, 0.0); | F5: var penaltyWeight = Math.Max(threshold.PenaltyWeight, 0.0); |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | var halfRange = Math.Max((optimalMax - optimalMin) / 2.0, 1.0); | F5: var halfRange = Math.Max((optimalMax - optimalMin) / 2.0, 1.0); |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | ? Math.Max(configuredWeight, 0.0) | F5: ? Math.Max(configuredWeight, 0.0) |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | => Math.Clamp(Math.Round(value, 4), 0.0, 1.0); | F5: => Math.Clamp(Math.Round(value, 4), 0.0, 1.0); |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | var bonus = Math.Max(centrality, 0.0) * bonusCap; | F5: var bonus = Math.Max(centrality, 0.0) * bonusCap; |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | ? Math.Max(configuredWeight, 0.0) | F5: ? Math.Max(configuredWeight, 0.0) |
| DreamGenClone.Infrastructure/RolePlay/CharacterStateScenarioMapper.cs | F5 | ? Math.Max(configuredWeight, 0.0) | F5: ? Math.Max(configuredWeight, 0.0) |
| DreamGenClone.Infrastructure/RolePlay/ConceptInjectionService.cs | F5 | var budget = Math.Max(1, context.BudgetCap); | F5: var budget = Math.Max(1, context.BudgetCap); |
| DreamGenClone.Infrastructure/RolePlay/ConceptInjectionService.cs | F5 | .Take(Math.Max(0, context.ReservedWillingnessQuota)) | F5: .Take(Math.Max(0, context.ReservedWillingnessQuota)) |
| DreamGenClone.Infrastructure/RolePlay/ConceptInjectionService.cs | F5 | .Take(Math.Max(0, context.ReservedScenarioQuota)) | F5: .Take(Math.Max(0, context.ReservedScenarioQuota)) |
| DreamGenClone.Infrastructure/RolePlay/DecisionPointService.cs | F3 | if ((actor.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50) >= 60) | F3: 50) >= 60) |
| DreamGenClone.Infrastructure/RolePlay/DecisionPointService.cs | F5 | return Math.Clamp(magnitude, 10, 50); | F5: return Math.Clamp(magnitude, 10, 50); |
| DreamGenClone.Infrastructure/RolePlay/DecisionPointService.cs | F1 | if ((actor.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50) >= 60) | F1: 50) >= 60) |
| DreamGenClone.Infrastructure/RolePlay/DecisionPointService.cs | F1 | var restraint = actor?.Restraint ?? 60; | F1: 60; |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F5 | command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 200)); | F5: command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 200)); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F5 | command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); | F5: command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | command.Parameters.AddWithValue("$timeOfDayManuallySet", state.TimeOfDayManuallySet ? 1 : 0); | F6: command.Parameters.AddWithValue("$timeOfDayManuallySet", state.TimeOfDayManually |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | ins.Parameters.AddWithValue("$isScenarioCandidate", score.IsScenarioCandidate ? 1 : 0); | F6: ins.Parameters.AddWithValue("$isScenarioCandidate", score.IsScenarioCandidate ?  |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | ins.Parameters.AddWithValue("$blocked", score.Blocked ? 1 : 0); | F6: ins.Parameters.AddWithValue("$blocked", score.Blocked ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | command.Parameters.AddWithValue("$isEncounterActive", state.IsEncounterActive ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEncounterActive", state.IsEncounterActive ?  |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | command.Parameters.AddWithValue("$semanticStepSucceeded", state.SemanticStepSucceeded ? 1 : 0); | F6: command.Parameters.AddWithValue("$semanticStepSucceeded", state.SemanticStepSucc |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | command.Parameters.AddWithValue("$isDefault", version.IsDefault ? 1 : 0); | F6: command.Parameters.AddWithValue("$isDefault", version.IsDefault ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | optionCmd.Parameters.AddWithValue("$isCustomResponseFallback", option.IsCustomResponseFallback ? 1 : 0); | F6: optionCmd.Parameters.AddWithValue("$isCustomResponseFallback", option.IsCustomRe |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | command.Parameters.AddWithValue("$eligible", eval.StageBEligible ? 1 : 0); | F6: command.Parameters.AddWithValue("$eligible", eval.StageBEligible ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F5 | command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); | F5: command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F6 | command.Parameters.AddWithValue("$semanticStepSucceeded", state.SemanticStepSucceeded ? 1 : 0); | F6: command.Parameters.AddWithValue("$semanticStepSucceeded", state.SemanticStepSucc |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F5 | command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); | F5: command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F5 | command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); | F5: command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); |
| DreamGenClone.Infrastructure/RolePlay/RolePlayStateRepository.cs | F5 | command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); | F5: command.Parameters.AddWithValue("$take", Math.Clamp(take, 1, 500)); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | var weight = int.TryParse(weightText, out var parsedWeight) ? Math.Clamp(parsedWeight, 1, 10) : 1; | F6: var weight = int.TryParse(weightText, out var parsedWeight) ? Math.Clamp(parsedW |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isTerminal", state.IsTerminal ? 1 : 0); | F6: command.Parameters.AddWithValue("$isTerminal", state.IsTerminal ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isSeeded", definition.IsSeeded ? 1 : 0); | F6: command.Parameters.AddWithValue("$isSeeded", definition.IsSeeded ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isInitial", state.IsInitial ? 1 : 0); | F6: command.Parameters.AddWithValue("$isInitial", state.IsInitial ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", transition.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", transition.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | DecayScale = Math.Clamp(Convert.ToDecimal(reader.GetValue(2)), 0m, 1m), | F5: DecayScale = Math.Clamp(Convert.ToDecimal(reader.GetValue(2)), 0m, 1m), |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | : Math.Clamp(assignment.Weight, 0m, 1m); | F5: : Math.Clamp(assignment.Weight, 0m, 1m); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F1 | IsEnabled = GetBool(item, "isEnabled") ?? true, | F1: true, |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | affinities.Add((statName, Math.Clamp(value, -5, 5), cells[2])); | F5: affinities.Add((statName, Math.Clamp(value, -5, 5), cells[2])); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | ScoreBoost = Math.Clamp(link.ScoreBoost, 1m, 100m), | F5: ScoreBoost = Math.Clamp(link.ScoreBoost, 1m, 100m), |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | ScoreBoost = Math.Clamp(Convert.ToDecimal(reader.GetValue(2)), 1m, 100m), | F5: ScoreBoost = Math.Clamp(Convert.ToDecimal(reader.GetValue(2)), 1m, 100m), |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | affinity.Value = Math.Clamp(affinity.Value, -5, 5); | F5: affinity.Value = Math.Clamp(affinity.Value, -5, 5); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isActive", definition.IsActive ? 1 : 0); | F6: command.Parameters.AddWithValue("$isActive", definition.IsActive ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | tracked.Value = Math.Clamp(tracked.Value + affinity.Value, -5, 5); | F5: tracked.Value = Math.Clamp(tracked.Value + affinity.Value, -5, 5); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isDefault", profile.IsDefault ? 1 : 0); | F6: command.Parameters.AddWithValue("$isDefault", profile.IsDefault ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", assignment.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", assignment.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | theme.Weight = Math.Clamp(theme.Weight, 1, 10); | F5: theme.Weight = Math.Clamp(theme.Weight, 1, 10); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", theme.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", theme.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | var weight = int.TryParse(weightText, out var parsedWeight) ? Math.Clamp(parsedWeight, 1, 10) : 1; | F5: var weight = int.TryParse(weightText, out var parsedWeight) ? Math.Clamp(parsedW |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F5 | cmd.Parameters.AddWithValue("$decayScale", (double)Math.Clamp(decayOverride.DecayScale, 0m, 1m)); | F5: cmd.Parameters.AddWithValue("$decayScale", (double)Math.Clamp(decayOverride.Deca |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F1 | IsEnabled = GetBool(item, "isEnabled") ?? true, | F1: true, |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", theme.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", theme.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", row.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/RPThemeService.cs | F6 | command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); | F6: command.Parameters.AddWithValue("$isEnabled", entry.IsEnabled ? 1 : 0); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioEligibilityService.cs | F3 | var avgConnection = (decimal)state.CharacterSnapshots.Average(x => x.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50); | F3: 50); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioEligibilityService.cs | F3 | var avgTension = (decimal)state.CharacterSnapshots.Average(x => x.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50); | F3: 50); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioEligibilityService.cs | F1 | var avgConnection = (decimal)state.CharacterSnapshots.Average(x => x.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50); | F1: 50); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioEligibilityService.cs | F1 | var avgTension = (decimal)state.CharacterSnapshots.Average(x => x.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50); | F1: 50); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioGuidanceGenerator.cs | F6 | ? sr : 50; | F6: ? sr : 50; |
| DreamGenClone.Infrastructure/RolePlay/ScenarioGuidanceGenerator.cs | F6 | return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; | F6: return profile.RuntimeEncounterStats.TryGetValue(key, out var val) ? val : 50; |
| DreamGenClone.Infrastructure/RolePlay/ScenarioGuidanceGenerator.cs | F6 | ? ppl : 50; | F6: ? ppl : 50; |
| DreamGenClone.Infrastructure/RolePlay/ScenarioGuidanceGenerator.cs | F6 | ? att : 50; | F6: ? att : 50; |
| DreamGenClone.Infrastructure/RolePlay/ScenarioGuidanceGenerator.cs | F6 | ? ia : 50; | F6: ? ia : 50; |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | _resetDecayReductionCap = (decimal)Math.Clamp(storyAnalysisOptions?.Value.ResetDecayReductionCap ?? 0d, 0d, 1d); | F5: 0d, 0d, 1d); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | _resetDecayReductionPerCycle = (decimal)Math.Clamp(storyAnalysisOptions?.Value.ResetDecayReductionPerCycle ?? 0d, 0d, 1d); | F5: 0d, 0d, 1d); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | ?.Select(x => (decimal)Math.Clamp(x, 0d, 1d)) | F5: ?.Select(x => (decimal)Math.Clamp(x, 0d, 1d)) |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | ? Math.Clamp(configured, 0, 100) | F5: ? Math.Clamp(configured, 0, 100) |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | var clamped = Math.Clamp(value, 0, 100); | F5: var clamped = Math.Clamp(value, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | return Math.Clamp(perCharacter, 0, 100); | F5: return Math.Clamp(perCharacter, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | return Math.Clamp(scale, 0m, 1m); | F5: return Math.Clamp(scale, 0m, 1m); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | return Math.Clamp(clamped + adjustment, 0, 100); | F5: return Math.Clamp(clamped + adjustment, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | baselines["Desire"] = Math.Clamp(storyAnalysisOptions?.Value.ResetDesireBaseline ?? 50, 0, 100); | F5: 50, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | baselines[key.Trim()] = Math.Clamp(value, 0, 100); | F5: baselines[key.Trim()] = Math.Clamp(value, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | var normalizedPull = Math.Clamp(pull, 0m, 1m); | F5: var normalizedPull = Math.Clamp(pull, 0m, 1m); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | var target = Math.Clamp(baseline, 0, 100); | F5: var target = Math.Clamp(baseline, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | _resetDecayReductionCap = (decimal)Math.Clamp(storyAnalysisOptions?.Value.ResetDecayReductionCap ?? 0d, 0d, 1d); | F1: 0d, 0d, 1d); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | StatRow("Tension", before.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50), | F1: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | StatRow("Connection", before.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50), | F1: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F6 | adjustment = delta > 0 ? 1 : -1; | F6: adjustment = delta > 0 ? 1 : -1; |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | _resetDecayReductionPerCycle = (decimal)Math.Clamp(storyAnalysisOptions?.Value.ResetDecayReductionPerCycle ?? 0d, 0d, 1d); | F1: 0d, 0d, 1d); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | var scheduleIndex = Math.Max(0, cycleIndex - 1); | F5: var scheduleIndex = Math.Max(0, cycleIndex - 1); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F3 | StatRow("Tension", before.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50), | F3: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F3 | StatRow("Connection", before.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50), | F3: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | baselines["Desire"] = Math.Clamp(storyAnalysisOptions?.Value.ResetDesireBaseline ?? 50, 0, 100); | F1: 50, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | return Math.Clamp(scale, 0m, 1m); | F5: return Math.Clamp(scale, 0m, 1m); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F3 | StatRow("Connection", before.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50), | F3: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | StatRow("Tension", before.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50), | F1: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F1 | StatRow("Connection", before.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50), | F1: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F3 | StatRow("Tension", before.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, after.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50), | F3: 50), |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | return Math.Clamp(perCharacter, 0, 100); | F5: return Math.Clamp(perCharacter, 0, 100); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | ?.Select(x => (decimal)Math.Clamp(x, 0d, 1d)) | F5: ?.Select(x => (decimal)Math.Clamp(x, 0d, 1d)) |
| DreamGenClone.Infrastructure/RolePlay/ScenarioLifecycleService.cs | F5 | ? Math.Clamp(configured, 0, 100) | F5: ? Math.Clamp(configured, 0, 100) |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | F5 | var completionPenalty = Math.Clamp(candidate.CompletionFitScorePenaltyPoints, 0m, 100m); | F5: var completionPenalty = Math.Clamp(candidate.CompletionFitScorePenaltyPoints, 0m |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | F5 | var confidence = Math.Clamp((double)score / 100d, 0d, 1d); | F5: var confidence = Math.Clamp((double)score / 100d, 0d, 1d); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | F5 | var successorBoost = Math.Clamp(candidate.SuccessorCausalityBoost, 0m, 100m); | F5: var successorBoost = Math.Clamp(candidate.SuccessorCausalityBoost, 0m, 100m); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | F5 | => Math.Clamp(decimal.Round(value, 4, MidpointRounding.AwayFromZero), 0m, 1m); | F5: => Math.Clamp(decimal.Round(value, 4, MidpointRounding.AwayFromZero), 0m, 1m); |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | F5 | ? Math.Clamp(decimal.Round(boostedGateAdjustedScore - completionPenalty, 3, MidpointRounding.AwayFromZero), 0m, 100m) | F5: ? Math.Clamp(decimal.Round(boostedGateAdjustedScore - completionPenalty, 3, Midp |
| DreamGenClone.Infrastructure/RolePlay/ScenarioSelectionService.cs | F5 | ? Math.Clamp(gateAdjustedScore + successorBoost, 0m, 100m) | F5: ? Math.Clamp(gateAdjustedScore + successorBoost, 0m, 100m) |
| DreamGenClone.Infrastructure/RolePlay/ThemeMachineEvaluator.cs | F5 | snapshot.TurnsInCurrentState = Math.Max(0, snapshot.TurnsInCurrentState) + 1; | F5: snapshot.TurnsInCurrentState = Math.Max(0, snapshot.TurnsInCurrentState) + 1; |
| DreamGenClone.Infrastructure/RolePlay/ThemeMachineEvaluator.cs | F5 | minimumTurns = Math.Max(0, (legacyInteractions + 2) / 3); | F5: minimumTurns = Math.Max(0, (legacyInteractions + 2) / 3); |
| DreamGenClone.Web/Application/RolePlay/ContinuationMarkerCatalog.cs | F6 | var beatStartTurn = currentAbsoluteTurn.HasValue ? currentAbsoluteTurn.Value - turnsInBeat : 0; | F6: var beatStartTurn = currentAbsoluteTurn.HasValue ? currentAbsoluteTurn.Value - t |
| DreamGenClone.Web/Application/RolePlay/EncounterSummaryJobHandler.cs | F5 | var rangeCount = Math.Max(0, record.EndInteractionIndex - record.StartInteractionIndex + 1); | F5: var rangeCount = Math.Max(0, record.EndInteractionIndex - record.StartInteractio |
| DreamGenClone.Web/Application/RolePlay/EncounterSummaryJobHandler.cs | F1 | record.Id, llmSummary.Length, reasoning?.Length ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/Evaluation/Gates/RegionContainmentGate.cs | F5 | var bandY0 = Math.Max(0, y0 - margin); | F5: var bandY0 = Math.Max(0, y0 - margin); |
| DreamGenClone.Web/Application/RolePlay/Evaluation/Gates/RegionContainmentGate.cs | F5 | var bandX0 = Math.Max(0, x0 - margin); | F5: var bandX0 = Math.Max(0, x0 - margin); |
| DreamGenClone.Web/Application/RolePlay/InteractionCommandService.cs | F5 | session.Interactions.Insert(Math.Clamp(originalPosition, 0, session.Interactions.Count), promoted); | F5: session.Interactions.Insert(Math.Clamp(originalPosition, 0, session.Interactions |
| DreamGenClone.Web/Application/RolePlay/InteractionCommandService.cs | F5 | original.ActiveAlternativeIndex = Math.Max(0, deletedIndex - 1); | F5: original.ActiveAlternativeIndex = Math.Max(0, deletedIndex - 1); |
| DreamGenClone.Web/Application/RolePlay/InteractionCommandService.cs | F5 | newIndex = Math.Clamp(newIndex, 0, maxIndex); | F5: newIndex = Math.Clamp(newIndex, 0, maxIndex); |
| DreamGenClone.Web/Application/RolePlay/IntimateBehavioralTextBuilder.cs | F5 | return Math.Clamp(score, 0, 10); | F5: return Math.Clamp(score, 0, 10); |
| DreamGenClone.Web/Application/RolePlay/LocationDetectionJobHandler.cs | F5 | var maxLen = Math.Min(content.Length, 300); | F5: var maxLen = Math.Min(content.Length, 300); |
| DreamGenClone.Web/Application/RolePlay/PhysicalAttributesFormatter.cs | F6 | var lTier = hasLength ? GetLengthTier(length!) : 4; | F6: var lTier = hasLength ? GetLengthTier(length!) : 4; |
| DreamGenClone.Web/Application/RolePlay/PhysicalAttributesFormatter.cs | F6 | var inches = match.Groups["inches"].Success ? int.Parse(match.Groups["inches"].Value) : 0; | F6: var inches = match.Groups["inches"].Success ? int.Parse(match.Groups["inches"].V |
| DreamGenClone.Web/Application/RolePlay/PhysicalAttributesFormatter.cs | F6 | var gTier = hasGirth ? GetGirthTier(girth!) : 4; | F6: var gTier = hasGirth ? GetGirthTier(girth!) : 4; |
| DreamGenClone.Web/Application/RolePlay/ProductionReconciliationService.cs | F1 | ByteLength = attempt.OutputByteLength ?? 0, | F1: 0, |
| DreamGenClone.Web/Application/RolePlay/Prompts/ActorProfileResolver.cs | F1 | var inScene = RolePlayScenePresenceHelper.IsActorInScene(session, actorName) ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ActorAssignmentSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/BehavioralFramesSlot.cs | F5 | return result[..Math.Max(1, maxChars)]; | F5: return result[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/BehavioralFramesSlot.cs | F1 | context.Session.Id, variant, frames?.Count ?? 0, statStates?.Count ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/BehavioralFramesSlot.cs | F1 | context.Session.Id, variant, frames?.Count ?? 0, statStates?.Count ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CharacterDataSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ContinuationOverrideSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/FinalInstructionSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/IntensityPacingSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/InteractionHistorySlot.cs | F5 | text = text[..Math.Max(1, maxChars)]; | F5: text = text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/InteractionHistorySlot.cs | F1 | var turnNum = entry?.TurnNumber ?? 0; | F1: 0; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/PinnedContextSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ScenarioContextSlot.cs | F1 | var turnIndex = context.TurnIndex ?? 0; | F1: 0; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ScenarioGuidanceSlot.cs | F5 | return trimmed.Length > 0 ? trimmed : text[..Math.Max(1, maxChars)]; | F5: return trimmed.Length > 0 ? trimmed : text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SceneAnchorSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SceneContinuityAnchorSlot.cs | F1 | : (totalInTurn ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SceneLocationLockSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SessionMemorySlot.cs | F5 | var thresholdEncounterNumber = Math.Max(1, actorSummaries.Max(s => s.EncounterNumber) - longTermThreshold.Value + 1); | F5: var thresholdEncounterNumber = Math.Max(1, actorSummaries.Max(s => s.EncounterNu |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SessionMemorySlot.cs | F5 | text = text[..Math.Max(1, maxChars)]; | F5: text = text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/StagedDirectionsSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/SystemPrimerSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/ThemeContractSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/TurnContextSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/UserDirectionSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/WorldStateSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/WritingStyleSlot.cs | F5 | var narrativeMax = Math.Min(style.WordTargetMax * 2, 1500); | F5: var narrativeMax = Math.Min(style.WordTargetMax * 2, 1500); |
| DreamGenClone.Web/Application/RolePlay/Prompts/Slots/WritingStyleSlot.cs | F5 | return text[..Math.Max(1, maxChars)]; | F5: return text[..Math.Max(1, maxChars)]; |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + signal, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + signal, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + scenarioPhaseSignal, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + scenarioPhaseSignal, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + choiceSignal, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + choiceSignal, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + suppressedDelta, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + suppressedDelta, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var highScale = (decimal)Math.Clamp((double)(AdaptiveStatCatalog.MaxValue - current) / highSpan, 0.0, 1.0); | F5: var highScale = (decimal)Math.Clamp((double)(AdaptiveStatCatalog.MaxValue - curr |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var flowBaselineScale = Math.Clamp(selectedScale + phaseStep, 1, 5); | F5: var flowBaselineScale = Math.Clamp(selectedScale + phaseStep, 1, 5); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var boundedDelta = Math.Clamp(delta, -25, 25); | F5: var boundedDelta = Math.Clamp(delta, -25, 25); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + 3, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + 3, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Breakdown.InteractionEvidenceSignal = Math.Clamp(trackerItem.Breakdown.InteractionEvidenceSignal + (double)appliedDelta, 0, 100); | F5: trackerItem.Breakdown.InteractionEvidenceSignal = Math.Clamp(trackerItem.Breakdo |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | stats[statName] = Math.Clamp(current + boundedDelta, 0, 100); | F5: stats[statName] = Math.Clamp(current + boundedDelta, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | return Math.Sign(affinityDelta) * Math.Clamp(scaledMagnitude, 1, 2); | F5: return Math.Sign(affinityDelta) * Math.Clamp(scaledMagnitude, 1, 2); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Breakdown.InteractionEvidenceSignal = Math.Clamp(trackerItem.Breakdown.InteractionEvidenceSignal + signal, 0, 100); | F5: trackerItem.Breakdown.InteractionEvidenceSignal = Math.Clamp(trackerItem.Breakdo |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + (double)appliedDelta, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + (double)appliedDelta, 0, 100) |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Breakdown.ScenarioPhaseSignal = Math.Clamp(scenarioPhaseSignal, 0, 100); | F5: trackerItem.Breakdown.ScenarioPhaseSignal = Math.Clamp(scenarioPhaseSignal, 0, 1 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Breakdown.InteractionEvidenceSignal = Math.Clamp(trackerItem.Breakdown.InteractionEvidenceSignal + suppressedDelta, 0, 100); | F5: trackerItem.Breakdown.InteractionEvidenceSignal = Math.Clamp(trackerItem.Breakdo |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var highSpan = Math.Max(1, AdaptiveStatCatalog.MaxValue - _semanticStatFinalBandHighStart); | F5: var highSpan = Math.Max(1, AdaptiveStatCatalog.MaxValue - _semanticStatFinalBand |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | var current = encounterStats.TryGetValue(rule.DimensionName, out var v) ? v : 50; | F6: var current = encounterStats.TryGetValue(rule.DimensionName, out var v) ? v : 50 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | var before = statsBefore.TryGetValue(stat.Key, out var existing) ? existing : 50; | F6: var before = statsBefore.TryGetValue(stat.Key, out var existing) ? existing : 50 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | adjustedDeltas[keyToReduce] += adjustedDeltas[keyToReduce] > 0 ? -1 : 1; | F6: adjustedDeltas[keyToReduce] += adjustedDeltas[keyToReduce] > 0 ? -1 : 1; |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | var dimCap = _semanticBehavioralDimensionPerTurnCapByDimension.TryGetValue(rule.DimensionName, out var c) ? c : 0; | F6: var dimCap = _semanticBehavioralDimensionPerTurnCapByDimension.TryGetValue(rule. |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | var sign = rawDelta < 0m ? -1m : 1m; | F6: var sign = rawDelta < 0m ? -1m : 1m; |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | var sign = drift < 0 ? -1 : 1; | F6: var sign = drift < 0 ? -1 : 1; |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F6 | var sign = appliedDelta < 0m ? -1m : 1m; | F6: var sign = appliedDelta < 0m ? -1m : 1m; |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var targetScale = Math.Clamp(flowBaselineScale, 1, 5); | F5: var targetScale = Math.Clamp(flowBaselineScale, 1, 5); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var magnitude = ScoreStatSignal(content, keywords, Math.Abs(perKeywordDelta), Math.Max(1, maxAbsDelta)); | F5: var magnitude = ScoreStatSignal(content, keywords, Math.Abs(perKeywordDelta), Ma |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var lowSpan = Math.Max(1, _semanticStatFinalBandLowStart - AdaptiveStatCatalog.MinValue); | F5: var lowSpan = Math.Max(1, _semanticStatFinalBandLowStart - AdaptiveStatCatalog.M |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var lowScale = (decimal)Math.Clamp((double)(current - AdaptiveStatCatalog.MinValue) / lowSpan, 0.0, 1.0); | F5: var lowScale = (decimal)Math.Clamp((double)(current - AdaptiveStatCatalog.MinVal |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var perThemeSemanticCap = Math.Max(0m, decimal.Round((decimal)_semanticEvidencePerTurnCap, 4, MidpointRounding.AwayFromZero)); | F5: var perThemeSemanticCap = Math.Max(0m, decimal.Round((decimal)_semanticEvidenceP |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var remainingMagnitude = Math.Max(0m, perThemeSemanticCap - alreadyAppliedMagnitude); | F5: var remainingMagnitude = Math.Max(0m, perThemeSemanticCap - alreadyAppliedMagnit |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var remainingMagnitude = Math.Max(0m, perStatTurnCap - alreadyAppliedMagnitude); | F5: var remainingMagnitude = Math.Max(0m, perStatTurnCap - alreadyAppliedMagnitude); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var remaining = Math.Max(0m, dimCap - applied); | F5: var remaining = Math.Max(0m, dimCap - applied); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | return Math.Min(6, (matchingGroups - 1) * 2); | F5: return Math.Min(6, (matchingGroups - 1) * 2); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _semanticStatFinalBandHighStart = Math.Max(0, storyAnalysisOptions?.Value.SemanticStatFinalBandHighStart ?? DefaultSemanticStatFinalBandHighStart); | F5: DefaultSemanticStatFinalBandHighStart); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _semanticEvidencePerTurnCap = Math.Max(0.0, storyAnalysisOptions?.Value.SemanticEvidencePerTurnCap ?? DefaultSemanticEvidencePerTurnCap); | F5: DefaultSemanticEvidencePerTurnCap); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F1 | _themeAffinityCapCommitted = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapCommitted ?? 1); | F1: 1); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F1 | _themeAffinityCapClimax = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapClimax ?? 2); | F1: 2); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _suppressedEvidencePerTurnCap = Math.Max(0.0, storyAnalysisOptions?.Value.SuppressedEvidencePerTurnCap ?? DefaultSuppressedEvidencePerTurnCap); | F5: DefaultSuppressedEvidencePerTurnCap); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _suppressedEvidenceMultiplier = Math.Clamp(storyAnalysisOptions?.Value.SuppressedEvidenceMultiplier ?? DefaultSuppressedEvidenceMultiplier, 0.0, 1.0); | F5: DefaultSuppressedEvidenceMultiplier, 0.0, 1.0); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _semanticStatFinalBandLowStart = Math.Max(0, storyAnalysisOptions?.Value.SemanticStatFinalBandLowStart ?? DefaultSemanticStatFinalBandLowStart); | F5: DefaultSemanticStatFinalBandLowStart); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F1 | _themeAffinityCapReset = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapReset ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | CharacterStatProfileV2Accessor.SetStat(charBlock, normalized, Math.Clamp(current + affinityDelta, 0, 100)); | F5: CharacterStatProfileV2Accessor.SetStat(charBlock, normalized, Math.Clamp(current |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | .Take(Math.Max(0, limit)) | F5: .Take(Math.Max(0, limit)) |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F1 | var inferredCount = inferredSignals?.Count ?? 0; | F1: 0; |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | CharacterStatProfileV2Accessor.SetStat(charBlock, normalized, Math.Clamp(current + bias, 0, 100)); | F5: CharacterStatProfileV2Accessor.SetStat(charBlock, normalized, Math.Clamp(current |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _earlyTurnThreshold = Math.Max(1, storyAnalysisOptions?.Value.AdaptiveEarlyTurnThreshold ?? DefaultEarlyTurnThreshold); | F5: DefaultEarlyTurnThreshold); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _earlyTurnPerStatDeltaCap = Math.Max(1, storyAnalysisOptions?.Value.AdaptiveEarlyTurnPerStatDeltaCap ?? DefaultEarlyTurnPerStatDeltaCap); | F5: DefaultEarlyTurnPerStatDeltaCap); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | Weight = Math.Clamp(theme.Weight, 1, 10), | F5: Weight = Math.Clamp(theme.Weight, 1, 10), |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | private static double Clamp01(double value) => Math.Clamp(Math.Round(value, 4), 0.0, 1.0); | F5: private static double Clamp01(double value) => Math.Clamp(Math.Round(value, 4),  |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | matchedTracker.Score = Math.Clamp(matchedTracker.Score + choiceSignal, 0, 100); | F5: matchedTracker.Score = Math.Clamp(matchedTracker.Score + choiceSignal, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | matchedTracker.Score = Math.Clamp(matchedTracker.Score + 3, 0, 100); | F5: matchedTracker.Score = Math.Clamp(matchedTracker.Score + 3, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | requestedTheme.Breakdown.ChoiceSignal = Math.Max(requestedTheme.Breakdown.ChoiceSignal, 30); | F5: requestedTheme.Breakdown.ChoiceSignal = Math.Max(requestedTheme.Breakdown.Choice |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _perTurnTotalDeltaBudget = Math.Max(1, storyAnalysisOptions?.Value.AdaptivePerTurnTotalDeltaBudget ?? DefaultPerTurnTotalDeltaBudget); | F5: DefaultPerTurnTotalDeltaBudget); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | return Math.Min(12, matches * weight); | F5: return Math.Min(12, matches * weight); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | return Math.Clamp(matches * perKeywordDelta, 0, maxDelta); | F5: return Math.Clamp(matches * perKeywordDelta, 0, maxDelta); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _themeAffinityStackLimit = Math.Max(1, storyAnalysisOptions?.Value.AdaptiveThemeAffinityStackLimit ?? DefaultThemeAffinityStackLimit); | F5: DefaultThemeAffinityStackLimit); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _themeAffinityCapClimax = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapClimax ?? 2); | F5: 2); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _themeAffinityCapBuildUp = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapBuildUp ?? 0); | F5: 0); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _themeAffinityCapApproaching = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapApproaching ?? 1); | F5: 1); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _themeAffinityCapCommitted = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapCommitted ?? 1); | F5: 1); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F1 | _themeAffinityCapApproaching = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapApproaching ?? 1); | F1: 1); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | _themeAffinityCapReset = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapReset ?? 0); | F5: 0); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F1 | _themeAffinityCapBuildUp = Math.Max(0, storyAnalysisOptions?.Value.AdaptiveThemeAffinityCapBuildUp ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + choiceSignal, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + choiceSignal, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | trackerItem.Score = Math.Clamp(trackerItem.Score + 3, 0, 100); | F5: trackerItem.Score = Math.Clamp(trackerItem.Score + 3, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var highSpan = Math.Max(1, AdaptiveStatCatalog.MaxValue - _semanticStatFinalBandHighStart); | F5: var highSpan = Math.Max(1, AdaptiveStatCatalog.MaxValue - _semanticStatFinalBand |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | return Math.Min(12, matches * weight); | F5: return Math.Min(12, matches * weight); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAdaptiveStateService.cs | F5 | var lowSpan = Math.Max(1, _semanticStatFinalBandLowStart - AdaptiveStatCatalog.MinValue); | F5: var lowSpan = Math.Max(1, _semanticStatFinalBandLowStart - AdaptiveStatCatalog.M |
| DreamGenClone.Web/Application/RolePlay/RolePlayAssistantPrompts.cs | F5 | var clampedMax = Math.Clamp(maxNotes, 1, 30); | F5: var clampedMax = Math.Clamp(maxNotes, 1, 30); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAssistantPrompts.cs | F6 | SectionWeight = phaseWeights.TryGetValue(x.Section, out var w) ? w : 999 | F6: SectionWeight = phaseWeights.TryGetValue(x.Section, out var w) ? w : 999 |
| DreamGenClone.Web/Application/RolePlay/RolePlayAssistantPrompts.cs | F5 | var clampedInfluence = Math.Clamp(influencePercent, 0, 100); | F5: var clampedInfluence = Math.Clamp(influencePercent, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAssistantPrompts.cs | F5 | var clampedMax = Math.Clamp(maxConstraints, 1, 20); | F5: var clampedMax = Math.Clamp(maxConstraints, 1, 20); |
| DreamGenClone.Web/Application/RolePlay/RolePlayAssistantPrompts.cs | F5 | var clampedMax = Math.Clamp(maxNotes, 1, 30); | F5: var clampedMax = Math.Clamp(maxNotes, 1, 30); |
| DreamGenClone.Web/Application/RolePlay/RolePlayCharacterStateMutator.cs | F5 | else { row.Confidence = Math.Clamp(row.Confidence - 15, 20, 85); row.KnowledgeSource = "last-known"; } | F5: else { row.Confidence = Math.Clamp(row.Confidence - 15, 20, 85); row.KnowledgeSo |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F6 | var avgDesire = snapshots.Count > 0 ? snapshots.Average(s => s.Desire) : 50.0; | F6: var avgDesire = snapshots.Count > 0 ? snapshots.Average(s => s.Desire) : 50.0; |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F6 | .TakeLast(session.ContextWindowSize > 0 ? session.ContextWindowSize : 12) | F6: .TakeLast(session.ContextWindowSize > 0 ? session.ContextWindowSize : 12) |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F6 | var avgDominance = snapshots.Count > 0 ? snapshots.Average(s => s.Dominance) : 50.0; | F6: var avgDominance = snapshots.Count > 0 ? snapshots.Average(s => s.Dominance) : 5 |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F6 | var avgRestraint = snapshots.Count > 0 ? snapshots.Average(s => s.Restraint) : 50.0; | F6: var avgRestraint = snapshots.Count > 0 ? snapshots.Average(s => s.Restraint) : 5 |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F6 | var avgLoyalty = snapshots.Count > 0 ? snapshots.Average(s => s.Loyalty) : 50.0; | F6: var avgLoyalty = snapshots.Count > 0 ? snapshots.Average(s => s.Loyalty) : 50.0; |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F1 | _includeCandidateMenuWhileObserving = rolePlayFeatureFlagsOptions?.Value.IncludeCandidateMenuWhileObserving ?? true; | F1: true; |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F1 | _enableLocationServices = rolePlayDecisionOptions?.Value.EnableLocationServices ?? true; | F1: true; |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F1 | reasoningLength = reasoningContent?.Length ?? 0, | F1: 0, |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F5 | var adjustedValue = Math.Clamp((int)profile.Intensity + offset, 0, levelCount - 1); | F5: var adjustedValue = Math.Clamp((int)profile.Intensity + offset, 0, levelCount -  |
| DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs | F1 | var maxPromptChars = session.MaxPromptChars ?? 35000; | F1: 35000; |
| DreamGenClone.Web/Application/RolePlay/RolePlayDebugEventService.cs | F5 | var limit = Math.Clamp(take, 50, 2000); | F5: var limit = Math.Clamp(take, 50, 2000); |
| DreamGenClone.Web/Application/RolePlay/RolePlayDebugEventService.cs | F5 | var limit = Math.Clamp(take, 20, 2000); | F5: var limit = Math.Clamp(take, 20, 2000); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | _completedScenarioRepeatPenaltyFloor = (decimal)Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioRepeatPenaltyFloor ?? 0.40, 0d, 1d); | F5: 0.40, 0d, 1d); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | _completedScenarioRepeatPenaltyPerRun = (decimal)Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioRepeatPenaltyPerRun ?? 0.20, 0d, 1d); | F5: 0.20, 0d, 1d); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | _completedScenarioRecentPenaltyMultiplier = (decimal)Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioRecentPenaltyMultiplier ?? 0.65, 0d, 1d); | F5: 0.65, 0d, 1d); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | Priority: Math.Max(1, 5 - index), | F5: Priority: Math.Max(1, 5 - index), |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | _completedScenarioFitScorePenaltyPoints = Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioFitScorePenaltyPoints ?? 20m, 0m, 100m); | F5: 20m, 0m, 100m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | completedTheme.Score = Math.Round(Math.Max(0, completedTheme.Score - (double)_completedScenarioThemeScorePenalty), 4); | F5: completedTheme.Score = Math.Round(Math.Max(0, completedTheme.Score - (double)_co |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | o => Math.Clamp(o.DecayScale, 0m, 1m), | F5: o => Math.Clamp(o.DecayScale, 0m, 1m), |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | adjustedRestraintDelta = Math.Min(-1, adjustedRestraintDelta); | F5: adjustedRestraintDelta = Math.Min(-1, adjustedRestraintDelta); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | _completedScenarioThemeCooldownTurns = Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioThemeCooldownTurns ?? 10, 0, 200); | F5: 10, 0, 200); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | _completedScenarioThemeScorePenalty = Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioThemeScorePenalty ?? 10, 0, 100); | F5: 10, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F4 | catch { /* Best-effort; scenario may not be loaded. */ } | F4: catch { /* Best-effort; scenario may not be loaded. */ } |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F4 | catch { /* Best-effort; theme may not be loaded. */ } | F4: catch { /* Best-effort; theme may not be loaded. */ } |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F4 | catch { /* Best-effort. */ } | F4: catch { /* Best-effort. */ } |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50)) >= threshold | F3: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50)) >= threshold | F3: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | : Math.Max(1, Math.Min(session.SceneContinueBatchSize, sceneActors.Count)); | F5: : Math.Max(1, Math.Min(session.SceneContinueBatchSize, sceneActors.Count)); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | BatchSize = Math.Clamp(session.SceneContinueBatchSize, 1, 6), | F5: BatchSize = Math.Clamp(session.SceneContinueBatchSize, 1, 6), |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | .TakeLast(Math.Max(1, take)) | F5: .TakeLast(Math.Max(1, take)) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | .Skip(ctxStart).Take(Math.Max(0, ctxEnd - ctxStart)) | F5: .Skip(ctxStart).Take(Math.Max(0, ctxEnd - ctxStart)) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | .Take(Math.Clamp(take, 1, 4)) | F5: .Take(Math.Clamp(take, 1, 4)) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | preferencePriority = Math.Clamp(assignment.Weight, 0m, 1m); | F5: preferencePriority = Math.Clamp(assignment.Weight, 0m, 1m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | .OrderBy(x => Guid.TryParse(x.Key, out _) ? 1 : 0) | F6: .OrderBy(x => Guid.TryParse(x.Key, out _) ? 1 : 0) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | carryOverTurns = outcome == "Advanced" ? v2State.TurnsInCurrentBeat : 0, | F6: carryOverTurns = outcome == "Advanced" ? v2State.TurnsInCurrentBeat : 0, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var rangeCount = Math.Max(0, endInteractionIndex - startInteractionIndex + 1); | F5: var rangeCount = Math.Max(0, endInteractionIndex - startInteractionIndex + 1); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var normalized = Math.Clamp(value, 0m, 1m); | F5: var normalized = Math.Clamp(value, 0m, 1m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var previousPhaseTurnCount = Math.Max(0, v2State.TurnCountInPhase); | F5: var previousPhaseTurnCount = Math.Max(0, v2State.TurnCountInPhase); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | map.ToDictionary(x => x.Key, x => x.Value >= 0 ? 1 : -1, StringComparer.OrdinalIgnoreCase)), | F6: map.ToDictionary(x => x.Key, x => x.Value >= 0 ? 1 : -1, StringComparer.OrdinalI |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | var generatedSinceLastEval = incrementTurnCount ? 1 : 0; | F6: var generatedSinceLastEval = incrementTurnCount ? 1 : 0; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | double GetScore(string name) => scoreLookup.TryGetValue(name, out var s) ? s : 0.0; | F6: double GetScore(string name) => scoreLookup.TryGetValue(name, out var s) ? s : 0 |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | d => charEncProfile.EncounterStats.TryGetValue(d.Name, out var v) ? v : 50, | F6: d => charEncProfile.EncounterStats.TryGetValue(d.Name, out var v) ? v : 50, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F6 | d => encProfile.EncounterStats.TryGetValue(d.Name, out var v) ? v : 50, | F6: d => encProfile.EncounterStats.TryGetValue(d.Name, out var v) ? v : 50, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | score += Math.Clamp(turnOverride.ResponsePriority.Value, 0, 100); | F5: score += Math.Clamp(turnOverride.ResponsePriority.Value, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | successorTrackerItem.Score = Math.Round(Math.Max(0, successorTrackerItem.Score + (double)successor.ScoreBoost), 4); | F5: successorTrackerItem.Score = Math.Round(Math.Max(0, successorTrackerItem.Score + |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | row.Confidence = Math.Clamp(row.Confidence - 15, 20, 85); | F5: row.Confidence = Math.Clamp(row.Confidence - 15, 20, 85); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | return Math.Clamp(decimal.Round(normalized * multiplier, 4, MidpointRounding.AwayFromZero), 0m, 1m); | F5: return Math.Clamp(decimal.Round(normalized * multiplier, 4, MidpointRounding.Awa |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | return Math.Clamp(normalized, 0m, 1m); | F5: return Math.Clamp(normalized, 0m, 1m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var cwSize = Math.Max(12, session.ContextWindowSize); | F5: var cwSize = Math.Max(12, session.ContextWindowSize); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var interactionCount = Math.Max(0, session.AdaptiveState.TurnsSinceCommitment); | F5: var interactionCount = Math.Max(0, session.AdaptiveState.TurnsSinceCommitment); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.Interactions.Count - cwSize); | F5: var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.In |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var batchSize = Math.Max(1, Math.Min(session.SceneContinueBatchSize, sceneActors.Count)); | F5: var batchSize = Math.Max(1, Math.Min(session.SceneContinueBatchSize, sceneActors |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var ctx = session.Interactions.Skip(ctxStart).Take(Math.Max(0, ctxEnd - ctxStart)).Where(x => !x.IsExcluded).Select(x => $"[{x.InteractionType}] {x.ActorName}: {x.Content}").ToList(); | F5: var ctx = session.Interactions.Skip(ctxStart).Take(Math.Max(0, ctxEnd - ctxStart |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F3: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enableAdaptiveStateUpdates = rolePlayFeatureFlagsOptions?.Value.EnableAdaptiveStateUpdates ?? true; | F1: true; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enableAutoSteer = rolePlayDecisionOptions?.Value.EnableAutoSteer ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _completedScenarioThemeCooldownTurns = Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioThemeCooldownTurns ?? 10, 0, 200); | F1: 10, 0, 200); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _completedScenarioThemeScorePenalty = Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioThemeScorePenalty ?? 10, 0, 100); | F1: 10, 0, 100); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enableDecisionPrompts = rolePlayDecisionOptions?.Value.EnableDecisionPrompts ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enableSceneLocationDecisionPrompts = rolePlayDecisionOptions?.Value.EnableSceneLocationDecisionPrompts ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enableSemanticInference = rolePlayFeatureFlagsOptions?.Value.EnableSemanticInference ?? true; | F1: true; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enableLocationServices = rolePlayDecisionOptions?.Value.EnableLocationServices ?? true; | F1: true; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _enablePhaseChangeDecisionPrompts = rolePlayDecisionOptions?.Value.EnablePhaseChangeDecisionPrompts ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | DefinitionVersion = state.ThemeMachineSnapshot?.DefinitionVersion ?? 0, | F1: 0, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | SuccessorCausalityBoost: (decimal)(assignmentTrackerItem?.Breakdown.SuccessorCausalityBoost ?? 0), | F1: 0), |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | CompletionFitScorePenaltyPoints: (decimal)(selectedTrackerItem?.Breakdown.CompletionFitScorePenalty ?? 0)); | F1: 0)); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | Configured: ReadNullableBool(root, "configured") ?? false, | F1: false, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | SuccessorCausalityBoost: (decimal)(selectedTrackerItem?.Breakdown.SuccessorCausalityBoost ?? 0), | F1: 0), |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _completedScenarioRepeatPenaltyFloor = (decimal)Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioRepeatPenaltyFloor ?? 0.40, 0d, 1d); | F1: 0.40, 0d, 1d); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _completedScenarioRepeatPenaltyPerRun = (decimal)Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioRepeatPenaltyPerRun ?? 0.20, 0d, 1d); | F1: 0.20, 0d, 1d); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _completedScenarioFitScorePenaltyPoints = Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioFitScorePenaltyPoints ?? 20m, 0m, 100m); | F1: 20m, 0m, 100m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _completedScenarioRecentPenaltyMultiplier = (decimal)Math.Clamp(storyAnalysisOptions?.Value.CompletedScenarioRecentPenaltyMultiplier ?? 0.65, 0d, 1d); | F1: 0.65, 0d, 1d); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _suppressNarrativeAfterDecision = rolePlayDecisionOptions?.Value.SuppressNarrativeAfterDecision ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | ? (commitResult.SelectedEvaluation?.FitScore ?? activeScenarioEvaluation?.FitScore ?? 0m) | F1: 0m) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F1: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50)) >= threshold | F1: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50)) >= threshold | F1: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | : (activeScenarioEvaluation?.Confidence ?? 0m); | F1: 0m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | : (activeScenarioEvaluation?.FitScore ?? 0m); | F1: 0m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | ? (commitResult.SelectedEvaluation?.Confidence ?? activeScenarioEvaluation?.Confidence ?? 0m) | F1: 0m) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | var inScene = RolePlayScenePresenceHelper.IsActorInScene(session, character.Name.Trim()) ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | alreadyCompleted = v2State.ThemeMachineSnapshot?.ReturnBeatCompleted ?? false | F1: false |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | hasMapping = reloaded?.SemanticEventMappings.Any(x => string.Equals(x.EventId, "encounter-completed", StringComparison.OrdinalIgnoreCase)) ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | CompletionFitScorePenaltyPoints: (decimal)(assignmentTrackerItem?.Breakdown.CompletionFitScorePenalty ?? 0))); | F1: 0))); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | _suppressNarrativeAfterPhaseChange = rolePlayDecisionOptions?.Value.SuppressNarrativeAfterPhaseChange ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | participateInAutoContinue = ov?.ParticipateInAutoContinue ?? true, | F1: true, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | return RolePlayScenePresenceHelper.IsActorInScene(session, actorName) ?? false; | F1: false; |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | previousV2State?.TurnCountInPhase ?? -1, | F1: -1, |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | ? (commitResult.SelectedEvaluation?.FitScore ?? activeScenarioEvaluation?.FitScore ?? 0m) | F1: 0m) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F1: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var cwSize = Math.Max(12, session.ContextWindowSize); | F5: var cwSize = Math.Max(12, session.ContextWindowSize); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | ? (commitResult.SelectedEvaluation?.Confidence ?? activeScenarioEvaluation?.Confidence ?? 0m) | F1: 0m) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50)) >= threshold | F3: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50)) >= threshold | F1: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50)) >= threshold | F1: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | \|\| Math.Abs((snapshot.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50) - (old.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50)) >= threshold | F3: 50)) >= threshold |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | Priority: Math.Max(1, 5 - index), | F5: Priority: Math.Max(1, 5 - index), |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F4 | catch { /* Best-effort. */ } | F4: catch { /* Best-effort. */ } |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F3: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.Interactions.Count - cwSize); | F5: var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.In |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | return Math.Clamp(normalized, 0m, 1m); | F5: return Math.Clamp(normalized, 0m, 1m); |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F1: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F3: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.Interactions.Count - cwSize); | F5: var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.In |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F5 | var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.Interactions.Count - cwSize); | F5: var ctxStart = ixIdx >= 0 ? Math.Max(0, ixIdx - cwSize) : Math.Max(0, session.In |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F3 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F3: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs | F1 | .Select(s => new { s.CharacterId, s.Desire, s.Restraint, Tension = s.RuntimeEncounterStats?.GetValueOrDefault("Tension") ?? 50, Connection = s.RuntimeEncounterStats?.GetValueOrDefault("Connection") ?? 50 }) | F1: 50 }) |
| DreamGenClone.Web/Application/RolePlay/RolePlayStyleResolver.cs | F6 | var selectedScale = NormalizeCharacterScale(baseIntensityLevel.HasValue ? (int)baseIntensityLevel.Value : 1); | F6: var selectedScale = NormalizeCharacterScale(baseIntensityLevel.HasValue ? (int)b |
| DreamGenClone.Web/Application/RolePlay/RolePlayStyleResolver.cs | F5 | return Math.Clamp(scale, 1, 5); | F5: return Math.Clamp(scale, 1, 5); |
| DreamGenClone.Web/Application/RolePlay/SemanticInteractionAnalysisJobHandler.cs | F6 | var contextStartIndexByWatermark = watermarkIndex >= 0 ? watermarkIndex + 1 : 0; | F6: var contextStartIndexByWatermark = watermarkIndex >= 0 ? watermarkIndex + 1 : 0; |
| DreamGenClone.Web/Application/RolePlay/SemanticInteractionAnalysisJobHandler.cs | F5 | var contextStartIndexByWindow = Math.Max(0, interactionIndex - session.ContextWindowSize); | F5: var contextStartIndexByWindow = Math.Max(0, interactionIndex - session.ContextWi |
| DreamGenClone.Web/Application/RolePlay/SemanticInteractionAnalysisJobHandler.cs | F5 | .Take(Math.Max(0, interactionIndex - contextStartIndex)) | F5: .Take(Math.Max(0, interactionIndex - contextStartIndex)) |
| DreamGenClone.Web/Application/RolePlay/SteerGenerationJobHandler.cs | F6 | var value = c.EncounterDimensions.TryGetValue(dim.Name, out var dv) ? (int)dv : 50; | F6: var value = c.EncounterDimensions.TryGetValue(dim.Name, out var dv) ? (int)dv :  |
| DreamGenClone.Web/Application/RolePlay/SteerGenerationJobHandler.cs | F1 | payload.SessionId, record.Succeeded, parsed?.Characters.Count ?? 0); | F1: 0); |
| DreamGenClone.Web/Application/RolePlay/SteerGenerationJobHandler.cs | F1 | characterCount = parsed?.Characters.Count ?? 0, | F1: 0, |

## Exclusions

445 media-pipeline files are excluded from the RP fallback scan with the reason
`media pipeline, not RP engine behavior`. The full list lives in `rp-fallback-debt.json` (`exclusions`).
Categories: scene image, scene asset, scene beat, scene moment, production media, video, LoRA, pose, body,
wardrobe, character/image identity, reference application, ComfyUI, spatial, and image tooling.

## How to retire an entry

1. Fix the fallback in code: read the value from configuration or the DB catalog, or fail fast when it is missing
   (never substitute a literal default).
2. Run the full suite. `RolePlayNoFallbackGuardTests.LegacyFolders_MatchTheDebtList` now reports the fixed site as
   "debt fixed".
3. Remove the entry from `rp-fallback-debt.json` and lower `baselineCount` by the number of removed entries.
4. Never add a new entry to make the test pass; a new fallback in legacy code is a bug fix (O-6), not new debt.

