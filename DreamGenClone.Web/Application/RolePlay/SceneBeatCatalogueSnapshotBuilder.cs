using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed record SceneBeatCatalogueInputSnapshot(
    int SchemaVersion,
    string SessionId,
    string TurnId,
    int TurnIndex,
    string TurnKind,
    DateTime StartedUtc,
    DateTime CompletedUtc,
    string TurnMembershipSha256,
    IReadOnlyList<SceneBeatCatalogueEvidenceSnapshot> Evidence,
    IReadOnlyList<SceneBeatCatalogueProfileSnapshot> Profiles,
    IReadOnlyList<string> Locations);

public sealed record SceneBeatCatalogueEvidenceSnapshot(
    string Key,
    int SourceOrder,
    string InteractionId,
    string ActorName,
    string InteractionType,
    string Content,
    DateTime CreatedAt,
    string SourceSha256);

public sealed record SceneBeatCatalogueProfileSnapshot(
    string Key,
    string? CharacterId,
    string Name,
    string Role,
    string Gender,
    string Description,
    string Appearance,
    string Clothing,
    bool IsPersona,
    string SourceSha256,
    // B-196 §5.2: the character's linked wardrobe item (the SceneAssets.Id whose approved image the beat pipeline's
    // WardrobeContinuity reference binds), or null when the character has no linked item with an approved image.
    // Additive and nullable, so a persisted catalogue written before the field deserializes unchanged.
    string? WardrobeAssetId = null);

public sealed class SceneBeatCatalogueSnapshotBuilder
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Nullable at the COMPOSITION boundary only: the app (Program.cs) always registers the readiness resolver, so the
    // app's one decision path is intact. A host that composes the beat pipeline without the wardrobe stack — the corpus
    // benchmark harness — gets profiles with no wardrobe reference, which is the honest statement that the harness
    // does not measure wardrobe binding, not a substituted value.
    private readonly ICharacterWardrobeReadinessResolver? _wardrobeReadiness;
    private readonly ILogger<SceneBeatCatalogueSnapshotBuilder> _logger;

    public SceneBeatCatalogueSnapshotBuilder(
        ICharacterWardrobeReadinessResolver? wardrobeReadiness,
        ILogger<SceneBeatCatalogueSnapshotBuilder> logger)
    {
        _wardrobeReadiness = wardrobeReadiness;
        _logger = logger;
    }

    public async Task<SceneBeatCatalogueInputSnapshot> BuildAsync(
        FullTurnContext fullTurn,
        RolePlaySession session,
        IReadOnlyList<Character>? characters,
        IReadOnlyList<string>? locations = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fullTurn);
        ArgumentNullException.ThrowIfNull(session);

        var turn = fullTurn.Turn
            ?? throw new InvalidOperationException("Beat Catalogue snapshot creation requires a persisted RolePlayV2Turn.");
        if (turn.Status != DreamGenClone.Domain.RolePlay.RolePlayTurnStatus.Completed || turn.CompletedUtc is null)
            throw new InvalidOperationException($"Beat Catalogue snapshot creation requires completed turn '{turn.TurnId}'.");
        if (!string.Equals(turn.SessionId, session.Id, StringComparison.Ordinal))
            throw new InvalidOperationException($"Turn '{turn.TurnId}' does not belong to session '{session.Id}'.");
        if (turn.OutputInteractionIds.Count == 0)
            throw new InvalidOperationException($"Turn '{turn.TurnId}' has no authoritative output interactions.");

        var membership = turn.OutputInteractionIds
            .Prepend(turn.InputInteractionId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Cast<string>()
            .ToList();
        if (membership.Distinct(StringComparer.OrdinalIgnoreCase).Count() != membership.Count)
            throw new InvalidOperationException($"Turn '{turn.TurnId}' contains duplicate interaction membership.");

        var interactionGroups = fullTurn.Interactions
            .GroupBy(interaction => interaction.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (interactionGroups.Any(group => group.Count() != 1))
            throw new InvalidOperationException($"Turn '{turn.TurnId}' contains duplicate loaded interactions.");

        var membershipSet = membership.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var interactionById = interactionGroups.ToDictionary(group => group.Key, group => group.Single(), StringComparer.OrdinalIgnoreCase);
        var missingIds = membership.Where(id => !interactionById.ContainsKey(id)).ToList();
        if (missingIds.Count > 0)
            throw new InvalidOperationException($"Turn '{turn.TurnId}' is missing authoritative interactions: {string.Join(", ", missingIds)}.");
        if (interactionById.Keys.Any(id => !membershipSet.Contains(id)))
            throw new InvalidOperationException($"Turn '{turn.TurnId}' includes interactions outside its authoritative membership.");

        var orderedInteractions = membership
            .Select(id => interactionById[id])
            .OrderBy(interaction => interaction.CreatedAt)
            .ThenBy(interaction => interaction.Id, StringComparer.Ordinal)
            .ToList();
        var narrativeInteractions = orderedInteractions
            .Where(interaction => string.Equals(interaction.ActorName, "Narrative", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (narrativeInteractions.Count != 1)
            throw new InvalidOperationException($"Turn '{turn.TurnId}' must contain exactly one authoritative Narrative interaction.");

        var narrative = narrativeInteractions[0];
        var evidence = new List<SceneBeatCatalogueEvidenceSnapshot>
        {
            CreateEvidence("n0", orderedInteractions.IndexOf(narrative), narrative)
        };
        evidence.AddRange(orderedInteractions
            .Where(interaction => !ReferenceEquals(interaction, narrative))
            .Select((interaction, index) => CreateEvidence($"c{index + 1}", orderedInteractions.IndexOf(interaction), interaction)));

        return new SceneBeatCatalogueInputSnapshot(
            CurrentSchemaVersion,
            session.Id,
            turn.TurnId,
            turn.TurnIndex,
            turn.TurnKind,
            turn.StartedUtc,
            turn.CompletedUtc.Value,
            Hash(membership),
            evidence,
            await CreateProfilesAsync(session, characters, cancellationToken),
            NormalizeLocations(locations));
    }

    private static IReadOnlyList<string> NormalizeLocations(IReadOnlyList<string>? locations)
        => (locations ?? [])
            .Where(location => !string.IsNullOrWhiteSpace(location))
            .Select(location => location.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(location => location, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public string Serialize(SceneBeatCatalogueInputSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, JsonOptions);
    }

    public IReadOnlyList<string> ResolveEvidenceInteractionIds(
        SceneBeatCatalogueInputSnapshot snapshot,
        IReadOnlyList<string> evidenceKeys)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return ResolveKeys(snapshot.Evidence, evidenceKeys, item => item.Key, item => item.InteractionId, "evidence");
    }

    public IReadOnlyList<string?> ResolveProfileCharacterIds(
        SceneBeatCatalogueInputSnapshot snapshot,
        IReadOnlyList<string> profileKeys)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return ResolveKeys(snapshot.Profiles, profileKeys, item => item.Key, item => item.CharacterId, "profile");
    }

    private async Task<IReadOnlyList<SceneBeatCatalogueProfileSnapshot>> CreateProfilesAsync(
        RolePlaySession session,
        IReadOnlyList<Character>? characters,
        CancellationToken cancellationToken)
    {
        // The persona is an ordinary cast member, not a separate participant: include every
        // scenario character as-is. The persona flag is derived from the authoritative
        // session.PersonaCharacterId so snapshot metadata stays accurate without treating the
        // persona differently for inclusion (IsPersona on scenario characters is unreliable).
        var personaCharacterId = session.PersonaCharacterId?.Trim();
        var sources = (characters ?? [])
            .Select(character => new ProfileSource(
                character.Id,
                RequiredName(character.Name, "Scenario character"),
                character.Role,
                character.Gender,
                character.Description ?? string.Empty,
                PhysicalAttributesFormatter.FormatVisualBlock(character.PhysicalAttributes),
                PhysicalAttributesFormatter.FormatVisualClothing(character.PhysicalAttributes),
                !string.IsNullOrWhiteSpace(personaCharacterId)
                    && string.Equals(character.Id?.Trim(), personaCharacterId, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(source => source.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(source => source.CharacterId, StringComparer.Ordinal)
            .ToList();

        if (sources.Select(source => source.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != sources.Count)
            throw new InvalidOperationException("Beat Catalogue snapshot character names must be unique.");

        var profiles = new List<SceneBeatCatalogueProfileSnapshot>(sources.Count);
        for (var index = 0; index < sources.Count; index++)
        {
            var source = sources[index];
            profiles.Add(new SceneBeatCatalogueProfileSnapshot(
                $"p{index}",
                source.CharacterId,
                source.Name,
                source.Role,
                source.Gender,
                source.Description,
                source.Appearance,
                source.Clothing,
                source.IsPersona,
                Hash([
                    source.CharacterId ?? string.Empty,
                    source.Name,
                    source.Role,
                    source.Gender,
                    source.Description,
                    source.Appearance,
                    source.Clothing,
                    source.IsPersona.ToString()
                ]),
                await ResolveWardrobeAssetIdAsync(source, cancellationToken)));
        }

        return profiles;
    }

    /// <summary>
    /// The character's linked wardrobe item for the beat pipeline's WardrobeContinuity reference (B-196 §5.2): the
    /// FIRST linked item that carries an approved image, in link order. A character with no links, no identity or no
    /// bindable item contributes null — the reference stays a requirement statement, exactly as before this existed.
    /// A BROKEN link (a missing or non-wardrobe asset) fails the build by name; only the documented absence of an
    /// identity or of an approved image is tolerated.
    /// </summary>
    private async Task<string?> ResolveWardrobeAssetIdAsync(ProfileSource source, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(source.CharacterId) || _wardrobeReadiness is null)
        {
            return null;
        }

        var readiness = await _wardrobeReadiness.TryResolveForOwnerAsync(source.CharacterId, cancellationToken);
        if (readiness is null)
        {
            _logger.LogDebug(
                "No wardrobe readiness for character {CharacterId}: the character has no identity owner, so its "
                + "beat profile carries no wardrobe reference.",
                source.CharacterId);
            return null;
        }

        return readiness.FirstOrDefault(item => item.IsBindable)?.Asset.Id;
    }

    private static SceneBeatCatalogueEvidenceSnapshot CreateEvidence(
        string key,
        int sourceOrder,
        RolePlayInteraction interaction)
        => new(
            key,
            sourceOrder,
            interaction.Id,
            interaction.ActorName,
            interaction.InteractionType.ToString(),
            interaction.Content,
            interaction.CreatedAt,
            Hash([
                interaction.Id,
                interaction.ActorName,
                interaction.InteractionType.ToString(),
                interaction.Content,
                interaction.CreatedAt.ToUniversalTime().ToString("O")
            ]));

    private static IReadOnlyList<TResult> ResolveKeys<TSource, TResult>(
        IReadOnlyList<TSource> sources,
        IReadOnlyList<string> keys,
        Func<TSource, string> keySelector,
        Func<TSource, TResult> valueSelector,
        string keyKind)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Count == 0)
            throw new InvalidOperationException($"At least one {keyKind} key is required.");
        if (keys.Any(string.IsNullOrWhiteSpace) || keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != keys.Count)
            throw new InvalidOperationException($"{keyKind} keys must be non-empty and unique.");

        var valuesByKey = sources.ToDictionary(keySelector, valueSelector, StringComparer.OrdinalIgnoreCase);
        var unknownKeys = keys.Where(key => !valuesByKey.ContainsKey(key)).ToList();
        if (unknownKeys.Count > 0)
            throw new InvalidOperationException($"Unknown {keyKind} keys: {string.Join(", ", unknownKeys)}.");
        return keys.Select(key => valuesByKey[key]).ToList();
    }

    private static string RequiredName(string? value, string source)
        => !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new InvalidOperationException($"{source} requires a name for Beat Catalogue snapshot creation.");

    private static string Hash(IEnumerable<string> values)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\u001F', values))));

    private sealed record ProfileSource(
        string? CharacterId,
        string Name,
        string Role,
        string Gender,
        string Description,
        string Appearance,
        string Clothing,
        bool IsPersona);
}