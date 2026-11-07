using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the seven <c>CharacterDefinition</c> entries of the Party cast (CONTENT-S2 section 3.15). Becky and Dean
/// bind the real legacy character templates, the husband is the session persona, and the four background agents are
/// generated scenario characters. Hard limits are empty in S2 (GEN-006 treats <c>[]</c> as valid) and the cast states
/// no backstory facts yet.
/// </summary>
public static class CharacterDefinitionConverter
{
    private sealed record CharacterSpec(
        string Id,
        CharacterIdentitySource Source,
        string? Ref,
        string Description,
        string Voice,
        IReadOnlyList<PresetOption> Personality,
        IReadOnlyList<PresetOption> SexualSelf);

    private static readonly IReadOnlyList<CharacterSpec> Specs =
    [
        new("char.becky", CharacterIdentitySource.LegacyCharacterTemplate, "de351eb3-69d3-421a-a762-79ae8ee183ed",
            "The wife of the Party: her stats equal the Loyal Good Wife profile (Desire 40, Restraint 85, Dominance 45, Loyalty 95, SelfRespect 80).",
            "Warm, careful, and more tired than she lets on.",
            [new PresetOption("wife.devoted", 0.7m), new PresetOption("wife.reserved", 0.3m)],
            [new PresetOption("sexself.low-libido", 0.5m), new PresetOption("sexself.balanced", 0.5m)]),
        new("char.dean", CharacterIdentitySource.LegacyCharacterTemplate, "a4894571-2513-4063-9e16-ef8c4f8134ed",
            "The other man of the Party: his stats are Desire 70, Restraint 85, Dominance 90, Loyalty 15, SelfRespect 90.",
            "Easy, amused, and used to being wanted.",
            [new PresetOption("om.charmer", 1m)],
            [new PresetOption("sexself.balanced", 0.5m), new PresetOption("sexself.high-libido", 0.5m)]),
        new("char.party-husband", CharacterIdentitySource.Persona, "51923303-fe6a-4e65-a657-bfa1b5995f71",
            "The husband: the session persona, controllable by the engine or the operator (B-193 section 3.1).",
            "Attentive where he can be, elsewhere when it matters.",
            [
                new PresetOption("husband.caring", 1m), new PresetOption("husband.controlling", 1m),
                new PresetOption("husband.inexperienced", 1m), new PresetOption("husband.resentful", 1m),
                new PresetOption("husband.distracted", 1m), new PresetOption("husband.oblivious", 1m),
                new PresetOption("husband.confident", 1m), new PresetOption("husband.watchful", 1m),
            ],
            [
                new PresetOption("sexself.low-libido", 1m), new PresetOption("sexself.balanced", 1m),
                new PresetOption("sexself.high-libido", 1m),
            ]),
        new("char.host", CharacterIdentitySource.ScenarioCharacter, "host",
            "The Party's host: sociable and attentive to the guests.",
            "A good host: drinks topped up, everyone included.",
            [new PresetOption("bg.host", 1m)],
            [new PresetOption("sexself.balanced", 1m)]),
        new("char.guest-1", CharacterIdentitySource.ScenarioCharacter, "guest-1",
            "A Party guest: sociable and not very discreet.",
            "Talks first and thinks about who is listening later.",
            [new PresetOption("bg.guest", 1m)],
            [new PresetOption("sexself.balanced", 1m)]),
        new("char.guest-2", CharacterIdentitySource.ScenarioCharacter, "guest-2",
            "A Party guest: perceptive and discreet.",
            "Notices everything and says almost none of it.",
            [new PresetOption("bg.observant-friend", 1m)],
            [new PresetOption("sexself.balanced", 1m)]),
        new("char.guest-3", CharacterIdentitySource.ScenarioCharacter, "guest-3",
            "A Party guest: low impulse control, and drinks.",
            "Loud, generous, and three drinks ahead of everyone.",
            [new PresetOption("bg.reveller", 1m)],
            [new PresetOption("sexself.balanced", 1m)]),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Convert(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Convert(CharacterSpec spec)
    {
        var payload = new CharacterDefinition(
            Identity: new CharacterIdentity(spec.Source, spec.Ref),
            Presets: new CharacterPresets(
                Personality: new PresetOptions(spec.Personality),
                SexualSelf: new PresetOptions(spec.SexualSelf),
                Circumstance: null),
            Narrow: null,
            HardLimits: [],
            StatedFacts: [],
            Voice: spec.Voice);

        return new ContentPackEntry(
            CatalogKinds.CharacterDefinition,
            spec.Id,
            "Global",
            spec.Id,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.15 " + spec.Id)),
            MigrationCommon.Serialize(payload));
    }
}
