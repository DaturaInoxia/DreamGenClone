using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed record SceneBeatProductionSourceSnapshot(
    int SchemaVersion,
    string CatalogueId,
    int CatalogueVersion,
    SceneBeatProductionBeatSnapshot Beat,
    SceneBeatProductionTurnSnapshot Turn,
    IReadOnlyList<SceneBeatCatalogueEvidenceSnapshot> Evidence,
    IReadOnlyList<SceneBeatCatalogueProfileSnapshot> Profiles,
    /// <summary>
    /// D-135 (2026-12-03): profile key → the wardrobe asset actually WORN at this beat's clock (null when the character
    /// wears nothing the studio can bind). Null for the whole map means the engine does not track a wardrobe for this
    /// session (a legacy session, or a catalogue built before this feature), and the assembler keeps the profile's
    /// turn-level <c>WardrobeAssetId</c>. A key present with a null value is an explicit "nothing bindable is worn".
    /// </summary>
    IReadOnlyDictionary<string, string?>? WardrobeAssetIdByProfileKey = null);

public sealed record SceneBeatProductionBeatSnapshot(
    string BeatId,
    int Order,
    string Label,
    string Synopsis,
    string PrimaryLocation,
    IReadOnlyList<SceneBeatProductionParticipantSnapshot> Participants,
    IReadOnlyList<string> EvidenceKeys);

public sealed record SceneBeatProductionParticipantSnapshot(string Name, string Involvement, string ProfileKey);

public sealed record SceneBeatProductionTurnSnapshot(
    string SessionId,
    string TurnId,
    int TurnIndex,
    string TurnKind,
    DateTime StartedUtc,
    DateTime CompletedUtc,
    string TurnMembershipSha256);

public sealed class SceneBeatProductionSnapshotBuilder
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISceneImageWardrobeContext? _wardrobeContext;
    private readonly ICharacterWardrobeReadinessResolver? _wardrobeReadiness;

    public SceneBeatProductionSnapshotBuilder(
        ISceneImageWardrobeContext? wardrobeContext = null,
        ICharacterWardrobeReadinessResolver? wardrobeReadiness = null)
    {
        _wardrobeContext = wardrobeContext;
        _wardrobeReadiness = wardrobeReadiness;
    }

    /// <summary>Builds the source snapshot without a per-beat wardrobe resolution (callers with no engine context).</summary>
    public SceneBeatProductionSourceSnapshot Build(SceneBeatCatalogue catalogue, SceneBeatCatalogueEntry entry)
        => BuildCore(catalogue, entry, wornWardrobeByProfileKey: null);

    /// <summary>
    /// D-135 (2026-12-03): builds the source snapshot with the wardrobe each participant is recorded WEARING at the
    /// beat's narrative interaction, so the Studio's WardrobeContinuity reference names the garment actually worn
    /// instead of the character's first linked item. A legacy session (the port returns null) or a deployment without
    /// the port keeps the previous turn-level binding.
    /// </summary>
    public async Task<SceneBeatProductionSourceSnapshot> BuildAsync(
        SceneBeatCatalogue catalogue,
        SceneBeatCatalogueEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(entry);

        var worn = await ResolveWornWardrobeAsync(catalogue, entry, cancellationToken);
        return BuildCore(catalogue, entry, worn);
    }

    private async Task<IReadOnlyDictionary<string, string?>?> ResolveWornWardrobeAsync(
        SceneBeatCatalogue catalogue,
        SceneBeatCatalogueEntry entry,
        CancellationToken cancellationToken)
    {
        if (_wardrobeContext is null || _wardrobeReadiness is null)
        {
            return null;
        }

        var source = Deserialize<SceneBeatCatalogueInputSnapshot>(catalogue.InputSnapshotJson, "catalogue input snapshot");
        var evidenceIds = Deserialize<string[]>(entry.EvidenceInteractionIdsJson, "Beat evidence interaction ids");
        var evidenceById = source.Evidence.ToDictionary(item => item.InteractionId, StringComparer.Ordinal);
        var narrative = evidenceIds
            .Select(id => evidenceById.TryGetValue(id, out var item) ? item : null)
            .FirstOrDefault(item => item is not null && string.Equals(item.Key, "n0", StringComparison.Ordinal));
        if (narrative is null)
        {
            return null;
        }

        var states = await _wardrobeContext.GetWornStateAsync(source.SessionId, narrative.InteractionId, cancellationToken);
        if (states is null)
        {
            // The engine does not track a wardrobe for this session (documented legacy behaviour).
            return null;
        }

        var participantNames = Deserialize<ParticipantInput[]>(entry.ParticipantSummaryJson, "Beat participants")
            .Select(item => item.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var map = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var profile in source.Profiles)
        {
            if (string.IsNullOrWhiteSpace(profile.CharacterId) || !participantNames.Contains(profile.Name))
            {
                continue;
            }

            // Only a garment actually worn may bind, and only when its wardrobe item carries an approved image. A worn
            // article with no approved image keeps the requirement statement (null) — the same documented absence the
            // turn-level binding already reported.
            string? bound = null;
            var state = states.FirstOrDefault(item =>
                string.Equals(item.CharacterId, profile.CharacterId, StringComparison.Ordinal));
            if (state is not null)
            {
                var active = state.Articles
                    .Where(article => !string.Equals(article.State, "Removed", StringComparison.Ordinal))
                    .ToList();
                var readiness = await _wardrobeReadiness.TryResolveForOwnerAsync(profile.CharacterId, cancellationToken);
                if (readiness is not null)
                {
                    foreach (var article in active)
                    {
                        var match = readiness.FirstOrDefault(item =>
                            item.IsBindable
                            && (string.Equals(item.Asset.Name, article.Garment, StringComparison.Ordinal)
                                || (article.Description is not null
                                    && string.Equals(item.Asset.NarrativeDescription, article.Description, StringComparison.Ordinal))));
                        if (match is not null)
                        {
                            bound = match.Asset.Id;
                            break;
                        }
                    }
                }
            }

            map[profile.Key] = bound;
        }

        return map;
    }

    private SceneBeatProductionSourceSnapshot BuildCore(
        SceneBeatCatalogue catalogue,
        SceneBeatCatalogueEntry entry,
        IReadOnlyDictionary<string, string?>? wornWardrobeByProfileKey)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(entry);
        if (catalogue.Status != SceneBeatCatalogueStatus.Complete)
            throw new InvalidOperationException($"Beat Production requires completed catalogue '{catalogue.Id}'.");
        if (!string.Equals(entry.CatalogueId, catalogue.Id, StringComparison.Ordinal))
            throw new InvalidOperationException($"Beat '{entry.BeatId}' does not belong to catalogue '{catalogue.Id}'.");
        if (!catalogue.Entries.Any(item => string.Equals(item.BeatId, entry.BeatId, StringComparison.Ordinal)))
            throw new InvalidOperationException($"Beat '{entry.BeatId}' is not a persisted member of catalogue '{catalogue.Id}'.");

        var source = Deserialize<SceneBeatCatalogueInputSnapshot>(catalogue.InputSnapshotJson, "catalogue input snapshot");
        if (source.SchemaVersion != SceneBeatCatalogueSnapshotBuilder.CurrentSchemaVersion)
            throw new InvalidOperationException($"Catalogue input snapshot schemaVersion {source.SchemaVersion} is unsupported.");
        if (!string.Equals(source.SessionId, catalogue.SessionId, StringComparison.Ordinal)
            || !string.Equals(source.TurnId, catalogue.TurnId, StringComparison.Ordinal))
            throw new InvalidOperationException("Catalogue input snapshot lineage does not match its persisted catalogue.");

        var evidenceIds = Deserialize<string[]>(entry.EvidenceInteractionIdsJson, "Beat evidence interaction ids");
        RequireUniqueNonEmpty(evidenceIds, "Beat evidence interaction ids");
        var evidenceById = source.Evidence.ToDictionary(item => item.InteractionId, StringComparer.Ordinal);
        var missingEvidence = evidenceIds.Where(id => !evidenceById.ContainsKey(id)).ToList();
        if (missingEvidence.Count > 0)
            throw new InvalidOperationException($"Beat evidence is missing from the immutable Turn snapshot: {string.Join(", ", missingEvidence)}.");
        var evidence = evidenceIds.Select(id => evidenceById[id]).ToList();
        if (!evidence.Any(item => string.Equals(item.Key, "n0", StringComparison.Ordinal)))
            throw new InvalidOperationException("Beat Production source must include Narrative evidence key n0.");

        var participants = Deserialize<ParticipantInput[]>(entry.ParticipantSummaryJson, "Beat participants");
        if (participants.Length == 0)
            throw new InvalidOperationException("Beat Production source requires at least one participant.");
        RequireUniqueNonEmpty(participants.Select(item => item.Name).ToList(), "Beat participant names");
        var profilesByName = source.Profiles.ToDictionary(item => item.Name, StringComparer.OrdinalIgnoreCase);
        var missingProfiles = participants.Where(item => !profilesByName.ContainsKey(item.Name)).Select(item => item.Name).ToList();
        if (missingProfiles.Count > 0)
            throw new InvalidOperationException($"Beat participants are missing immutable profiles: {string.Join(", ", missingProfiles)}.");
        var selectedProfiles = participants.Select(item => profilesByName[item.Name]).ToList();

        return new SceneBeatProductionSourceSnapshot(
            CurrentSchemaVersion,
            catalogue.Id,
            catalogue.Version,
            new SceneBeatProductionBeatSnapshot(
                entry.BeatId,
                entry.Order,
                entry.Label,
                entry.BeatSynopsis,
                entry.PrimaryLocation,
                participants.Select(item => new SceneBeatProductionParticipantSnapshot(
                    item.Name,
                    item.Involvement,
                    profilesByName[item.Name].Key)).ToList(),
                evidence.Select(item => item.Key).ToList()),
            new SceneBeatProductionTurnSnapshot(
                source.SessionId,
                source.TurnId,
                source.TurnIndex,
                source.TurnKind,
                source.StartedUtc,
                source.CompletedUtc,
                source.TurnMembershipSha256),
            evidence,
            selectedProfiles,
            wornWardrobeByProfileKey);
    }

    public string Serialize(SceneBeatProductionSourceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, JsonOptions);
    }

    private static T Deserialize<T>(string json, string source)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException($"{source} is required.");
        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions)
                ?? throw new InvalidOperationException($"{source} was null.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"{source} is invalid JSON.", ex);
        }
    }

    private static void RequireUniqueNonEmpty(IReadOnlyList<string> values, string source)
    {
        if (values.Any(string.IsNullOrWhiteSpace)
            || values.Distinct(StringComparer.OrdinalIgnoreCase).Count() != values.Count)
            throw new InvalidOperationException($"{source} must be non-empty and unique.");
    }

    private sealed record ParticipantInput(string Name, string Involvement);
}