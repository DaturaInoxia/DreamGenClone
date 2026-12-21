using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Infrastructure.RolePlay;

public sealed class EncounterSummaryService : IEncounterSummaryService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IRolePlayStateRepository _repository;
    private readonly ILogger<EncounterSummaryService> _logger;

    public EncounterSummaryService(IRolePlayStateRepository repository, ILogger<EncounterSummaryService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public Task<IReadOnlyList<EncounterSummaryRecord>> GenerateTemplatesAsync(
        NarrativePhaseTransitionEvent transitionEvent,
        AdaptiveScenarioState v2State,
        IReadOnlySet<string>? allowedCharacterIds = null,
        CancellationToken cancellationToken = default)
    {
        // Build the working character list.
        // When allowedCharacterIds is provided, use it as the authoritative list — this ensures
        // records are written even when CharacterSnapshots is empty (e.g. early-arc transitions
        // before the async semantic analysis job has populated snapshots). If a snapshot exists
        // for the character use it for the stats JSON; otherwise fall back to a zero-value stub.
        // When no allowedCharacterIds is provided, fall back to whatever snapshots exist.
        List<(string CharacterId, CharacterStatProfileV2 Snapshot)> characters;
        if (allowedCharacterIds is { Count: > 0 })
        {
            var snapshotMap = v2State.CharacterSnapshots
                .ToDictionary(s => s.CharacterId, StringComparer.OrdinalIgnoreCase);
            characters = allowedCharacterIds
                .Select(id => (id, snapshotMap.TryGetValue(id, out var snap)
                    ? snap
                    : new CharacterStatProfileV2 { CharacterId = id }))
                .ToList();
        }
        else
        {
            if (v2State.CharacterSnapshots.Count == 0)
            {
                _logger.LogDebug(
                    "GenerateTemplatesAsync: no character snapshots for session {SessionId} — returning empty list.",
                    transitionEvent.SessionId);
                return Task.FromResult<IReadOnlyList<EncounterSummaryRecord>>([]);
            }
            characters = v2State.CharacterSnapshots
                .Select(s => (s.CharacterId, s))
                .ToList();
        }

        var isArcCompletion = transitionEvent.ToPhase == NarrativePhase.Reset;
        var summaryType = isArcCompletion ? EncounterSummaryType.ArcCompletion : EncounterSummaryType.PhaseMilestone;
        var records = new List<EncounterSummaryRecord>(characters.Count);

        foreach (var (charId, snapshot) in characters)
        {
            var statsJson = JsonSerializer.Serialize(snapshot, JsonOptions);
            var templateSummary = isArcCompletion
                ? BuildArcCompletionTemplate(snapshot, v2State)
                : BuildPhaseMilestoneTemplate(snapshot, transitionEvent, v2State);

            records.Add(new EncounterSummaryRecord
            {
                Id                         = Guid.NewGuid().ToString("N"),
                SessionId                  = transitionEvent.SessionId,
                CharacterId                = charId,
                SummaryType                = summaryType,
                CycleIndex                 = v2State.CycleIndex,
                FromPhase                  = transitionEvent.FromPhase,
                ToPhase                    = transitionEvent.ToPhase,
                OccurredUtc                = transitionEvent.OccurredUtc,
                TurnCountInPhase    = v2State.TurnCountInPhase,
                SceneLocation              = v2State.CurrentSceneLocation,
                ActiveThemeId              = v2State.ResolveActiveThemeId(),
                FinishingMoveId            = null,
                PositionIdsJson            = "[]",
                CharacterStatsSnapshotJson = statsJson,
                TemplateSummary            = templateSummary,
                LlmSummary                 = null,
                LlmEnhancedUtc             = null
            });
        }

        _logger.LogInformation(
            "GenerateTemplatesAsync: generated {Count} {SummaryType} records for session {SessionId} cycle {CycleIndex}",
            records.Count, summaryType, transitionEvent.SessionId, v2State.CycleIndex);
        return Task.FromResult<IReadOnlyList<EncounterSummaryRecord>>(records);
    }

    public async Task SaveAsync(EncounterSummaryRecord record, CancellationToken cancellationToken = default)
    {
        await _repository.SaveEncounterSummaryAsync(record, cancellationToken);
        _logger.LogInformation(
            "Encounter summary saved: {RecordId} type={SummaryType} charId={CharacterId} session={SessionId} cycle={CycleIndex}",
            record.Id, record.SummaryType, record.CharacterId, record.SessionId, record.CycleIndex);
    }

    public Task UpdateLlmSummaryAsync(string summaryId, string llmSummary, DateTime llmEnhancedUtc, string? enrichmentPrompt = null, CancellationToken cancellationToken = default)
        => _repository.UpdateEncounterSummaryLlmAsync(summaryId, llmSummary, llmEnhancedUtc, enrichmentPrompt, cancellationToken);

    public async Task<IReadOnlyList<EncounterSummaryRecord>> LoadForSessionAsync(
        string sessionId,
        int maxMilestones,
        int currentCycleIndex,
        CancellationToken cancellationToken = default)
    {
        var all = await _repository.LoadEncounterSummariesForSessionAsync(sessionId, cancellationToken);

        // All arc completions (across all arcs)
        var arcCompletions = all
            .Where(s => s.SummaryType == EncounterSummaryType.ArcCompletion)
            .ToList();

        // Most recent N milestones for the current arc only
        var milestones = all
            .Where(s => s.SummaryType == EncounterSummaryType.PhaseMilestone && s.CycleIndex == currentCycleIndex)
            .OrderByDescending(s => s.OccurredUtc)
            .Take(maxMilestones)
            .OrderBy(s => s.OccurredUtc)
            .ToList();

        var result = new List<EncounterSummaryRecord>(arcCompletions.Count + milestones.Count);
        result.AddRange(arcCompletions);
        result.AddRange(milestones);
        return result;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<EncounterSummaryRecord>> GenerateEncounterCompletionTemplatesAsync(
        AdaptiveScenarioState v2State,
        int encounterNumber,
        string detectionEvidence,
        int startInteractionIndex,
        int endInteractionIndex,
        IReadOnlyDictionary<string, string>? characterInteractionsTexts = null,
        IReadOnlySet<string>? allowedCharacterIds = null,
        CancellationToken cancellationToken = default)
    {
        // B-058 Phase 2.5: build the participant list using the same allowedCharacterIds-first
        // pattern as GenerateTemplatesAsync, so NPCs detected mid-session also get memory entries.
        if (allowedCharacterIds is null || allowedCharacterIds.Count == 0)
        {
            _logger.LogDebug(
                "GenerateEncounterCompletionTemplatesAsync: no allowed characters supplied for session {SessionId} — returning empty list.",
                v2State.SessionId);
            return Task.FromResult<IReadOnlyList<EncounterSummaryRecord>>([]);
        }

        var snapshotMap = v2State.CharacterSnapshots
            .ToDictionary(s => s.CharacterId, StringComparer.OrdinalIgnoreCase);
        var characters = allowedCharacterIds
            .Select(id => (id, snapshotMap.TryGetValue(id, out var snap)
                ? snap
                : new CharacterStatProfileV2 { CharacterId = id }))
            .ToList();

        var records = new List<EncounterSummaryRecord>(characters.Count);
        foreach (var (charId, snapshot) in characters)
        {
            var statsJson = JsonSerializer.Serialize(snapshot, JsonOptions);
            // B-057 Phase 2.5: name resolution — snapshot has no DisplayName field; use
            // CharacterRole if set (e.g. "Wife", "Husband", "The Other Man"), else the Id.
            var displayName = !string.IsNullOrWhiteSpace(snapshot.CharacterRole)
                ? snapshot.CharacterRole!
                : charId;
            var charText = characterInteractionsTexts is not null
                && characterInteractionsTexts.TryGetValue(charId, out var ct)
                ? ct
                : null;
            var templateSummary = BuildEncounterCompletionTemplate(
                displayName, encounterNumber, v2State, detectionEvidence,
                charText);

            records.Add(new EncounterSummaryRecord
            {
                Id                       = Guid.NewGuid().ToString("N"),
                SessionId                = v2State.SessionId,
                CharacterId              = charId,
                SummaryType              = EncounterSummaryType.EncounterCompletion,
                CycleIndex               = v2State.CycleIndex,
                FromPhase                = v2State.CurrentPhase,
                ToPhase                  = v2State.CurrentPhase, // encounter boundary within a phase — no phase transition
                OccurredUtc              = DateTime.UtcNow,
                TurnCountInPhase  = v2State.TurnCountInPhase,
                EncounterNumber          = encounterNumber,
                DetectionEvidence        = detectionEvidence,
                StartInteractionIndex    = startInteractionIndex,
                EndInteractionIndex      = endInteractionIndex,
                SceneLocation           = v2State.CurrentSceneLocation,
                ActiveThemeId           = v2State.ResolveActiveThemeId(),
                FinishingMoveId         = null,
                PositionIdsJson         = "[]",
                CharacterStatsSnapshotJson = statsJson,
                TemplateSummary         = templateSummary,
                LlmSummary              = null,
                LlmEnhancedUtc          = null
            });
        }

        _logger.LogInformation(
            "GenerateEncounterCompletionTemplatesAsync: generated {Count} EncounterCompletion records for session {SessionId} cycle {CycleIndex} encounter {EncNum}",
            records.Count, v2State.SessionId, v2State.CycleIndex, encounterNumber);
        return Task.FromResult<IReadOnlyList<EncounterSummaryRecord>>(records);
    }

    private static string BuildEncounterCompletionTemplate(
        string displayName,
        int encounterNumber,
        AdaptiveScenarioState v2State,
        string detectionEvidence,
        string? encounterInteractionsText = null)
    {
        var location = string.IsNullOrWhiteSpace(v2State.CurrentSceneLocation)
            ? "unknown"
            : v2State.CurrentSceneLocation;
        var header = $"{displayName} — encounter {encounterNumber} of arc {v2State.CycleIndex + 1}. " +
                     $"Scene: {location}.";

        if (!string.IsNullOrWhiteSpace(encounterInteractionsText))
        {
            var body = TruncateForTemplate(encounterInteractionsText, 800);
            return header + "\n" + body;
        }

        var evidenceSnippet = string.IsNullOrWhiteSpace(detectionEvidence)
            ? "(no detection evidence)"
            : TruncateForTemplate(detectionEvidence, 240);
        return header + "\n" + evidenceSnippet;
    }

    private static string TruncateForTemplate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength) return text ?? string.Empty;
        return text.Substring(0, maxLength) + "…";
    }

    private static string BuildPhaseMilestoneTemplate(
        CharacterStatProfileV2 snapshot,
        NarrativePhaseTransitionEvent transitionEvent,
        AdaptiveScenarioState v2State)
    {
        var location = string.IsNullOrWhiteSpace(v2State.CurrentSceneLocation) ? "unknown" : v2State.CurrentSceneLocation;
        return $"{snapshot.CharacterId} — phase moved from {transitionEvent.FromPhase} to {transitionEvent.ToPhase}. " +
               $"Scene: {location}. Arc {v2State.CycleIndex + 1}, turn {v2State.TurnCountInPhase} in phase. " +
               $"Desire {snapshot.Desire}, Restraint {snapshot.Restraint}.";
    }

    private static string BuildArcCompletionTemplate(
        CharacterStatProfileV2 snapshot,
        AdaptiveScenarioState v2State)
    {
        var beatCode = v2State.CurrentBeatCode ?? "unknown";
        var themeName = v2State.PrimaryThemeId ?? "none";
        return $"{snapshot.CharacterId} completed arc {v2State.CycleIndex + 1}. Peak phase: Climax. " +
               $"Beat reached: {beatCode}. " +
               $"Theme: {themeName}. Finishing move: unknown. " +
               $"Desire {snapshot.Desire}, Restraint {snapshot.Restraint}.";
    }
}
