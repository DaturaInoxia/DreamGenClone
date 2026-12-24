using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The Party's test-side setup, D-134/D-150 (2026-12-01): the pack authors NO places (the Asset Manager is the single
/// author — operator ruling B), so a test that assembles its own session must supply them. And E1/`O-CD-11` needs the
/// Party in the ONE-suitor topology as a first-class fixture (no json-seam tricks): the setup object is edited in C# and
/// serialized with <see cref="DramaJson"/>, then handed to the session as its <c>ResolvedSetupJson</c>.
/// </summary>
internal static class PartySetupFixture
{
    /// <summary>Sam's agent id, the Party's second other man (a proper scenario character).</summary>
    internal const string SamAgent = "28d673b0-88ce-4932-a99e-65c5b4957412";

    /// <summary>
    /// The Party's places, with realistic privacy and one private room so a relocation can resolve. The
    /// <c>encounterRisk</c> values and the guest-room note are the authored readings the venue-fit data already carries
    /// for these places (D-263); the validator requires them for every place at or above the private edge (privacy >= 67).
    /// </summary>
    internal static readonly (string Id, string Label, string Owner, decimal Privacy, decimal EncounterRisk, string? RiskNote)[] Places =
    [
        ("hallway", "Hallway", "shared", 10m, 10m, "people pass through"),
        ("living-room", "Living room", "shared", 30m, 5m, null),
        ("kitchen", "Kitchen", "shared", 15m, 5m, null),
        ("garden", "Garden", "shared", 80m, 40m, null),
        ("game-room", "Game room", "shared", 40m, 10m, null),
        ("hot-tub", "Hot tub", "shared", 85m, 35m, null),
        ("guest-room", "Guest room", "other", 70m, 20m, "his own room; she could be talking to him"),
    ];

    /// <summary>The places as <see cref="LocationDefinition"/>s, for fixtures that assemble a selector request.</summary>
    internal static IReadOnlyList<LocationDefinition> LocationDefinitions()
        => Places.Select(place => new LocationDefinition(
            place.Id,
            place.Label,
            null,
            place.Privacy,
            Places.Where(other => !string.Equals(other.Id, place.Id, StringComparison.Ordinal))
                .Select(other => other.Id)
                .ToArray(),
            $"The {place.Label} of the party house.",
            Surfaces: ["floor", "seat", "wall"],
            Facilities: [],
            UndressLimit: "full",
            Sound: "muffled",
            Opportunity: "open",
            WalkIn: true,
            OwnerRole: place.Owner,
            EncounterRisk: place.EncounterRisk,
            RiskNote: place.RiskNote)).ToList();

    /// <summary>
    /// The setup payload the session should resolve, built from the pack's current setup: our places, and — when
    /// <paramref name="oneSuitor"/> — the second other man removed from cast, pairs and presence. Serialized with
    /// <see cref="DramaJson"/> so the shape is the engine's own, never hand-edited json.
    /// </summary>
    internal static async Task<string> SetupJsonAsync(DramaTestDb db, string scenarioId, bool oneSuitor = false)
    {
        var current = await db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, scenarioId)
            ?? throw new InvalidOperationException($"the pack seeds no setup for scenario '{scenarioId}'");
        var setup = (ScenarioSetup)PayloadSchemaValidator.Validate(
            CatalogKinds.ScenarioSetup, scenarioId, current.PayloadJson);

        var updated = setup with { Locations = LocationDefinitions() };
        if (oneSuitor)
        {
            updated = updated with
            {
                Cast = updated.Cast.Where(member => !string.Equals(member.AgentId, SamAgent, StringComparison.Ordinal)).ToList(),
                Pairs = updated.Pairs
                    .Where(pair => !string.Equals(pair.A, SamAgent, StringComparison.Ordinal)
                        && !string.Equals(pair.B, SamAgent, StringComparison.Ordinal))
                    .ToList(),
                StartPresence = updated.StartPresence
                    .Where(presence => !string.Equals(presence.AgentId, SamAgent, StringComparison.Ordinal))
                    .ToList(),
            };
        }

        return JsonSerializer.Serialize(updated, DramaJson.Options);
    }

    /// <summary>
    /// Seeds a place-rich version of the scenario's setup into the store (for fixtures whose session path reads the
    /// store's entry rather than a resolved json).
    /// </summary>
    internal static async Task SeedPlacesAsync(DramaTestDb db, string scenarioId, bool oneSuitor = false)
    {
        var current = await db.Catalog.GetCurrentAsync(CatalogKinds.ScenarioSetup, scenarioId)
            ?? throw new InvalidOperationException($"the pack seeds no setup for scenario '{scenarioId}'");
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.ScenarioSetup,
            scenarioId,
            current.Version,
            current.Scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            current.PackVersion,
            current.Title,
            current.Description,
            current.SourceJson,
            await SetupJsonAsync(db, scenarioId, oneSuitor),
            oneSuitor
                ? "hash-ScenarioSetup-with-places-one-suitor"
                : "hash-ScenarioSetup-with-places-two-suitors",
            DateTime.UtcNow,
            "test"));
    }
}
