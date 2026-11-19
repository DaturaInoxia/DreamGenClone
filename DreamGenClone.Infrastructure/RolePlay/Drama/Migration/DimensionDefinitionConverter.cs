using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-7 (G): the <c>DimensionDefinition</c> entries (CONTENT-S2 section 3.9) for every writable number in the S2
/// dimension registry (B-170 DATA-MODEL 5.1, B-193 section 3). Each is 0-100, precision 2, clamped, writable by effects,
/// drift and genesis. The label and help are what the guided editor shows beside the value.
/// </summary>
public static class DimensionDefinitionConverter
{
    private static readonly string[] AgentDims =
    [
        "need.attention", "need.intimacy", "need.sexual", "need.validation", "need.novelty", "need.security",
        "disposition.warmth", "disposition.impulseControl", "disposition.assertiveness", "disposition.selfRegard",
        "disposition.conscience", "disposition.guiltProneness", "disposition.discretion", "disposition.riskTolerance",
        "disposition.attentiveness", "disposition.perceptiveness", "disposition.jealousy", "disposition.exhibitionism",
        "disposition.voyeurism", "disposition.compersion", "disposition.receptivity", "disposition.boundaryFirmness",
        "disposition.attachment", "disposition.possessiveness", "disposition.sociability", "disposition.manipulativeness",
        "drive.pursuit", "drive.persistence", "sex.libido",
        // ARCHITECTURE-V2 10.1: how attractive the character is to others; a personality preset authors the range and
        // the directional attraction seed reads it as the target of every dyad.
        "appeal",
        "affect.arousal", "affect.guilt", "affect.thrill", "affect.tension", "affect.jealousy", "affect.intoxication",
        "affect.confidence", "circ.financialDependence", "circ.workLoad",
    ];

    private static readonly string[] DyadDims =
    [
        "trust", "closeness", "attraction", "resentment", "power", "commitment", "love", "respect", "rivalry",
        "familiarity", "access", "friction", "stakes",
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(AgentDims.Length + DyadDims.Length + 6);
        foreach (var path in AgentDims)
        {
            entries.Add(Definition("agent." + path, path, DimensionOwner.Agent, symmetric: false));
        }

        foreach (var path in DyadDims)
        {
            entries.Add(Definition("dyad." + path, path, DimensionOwner.Dyad, symmetric: false));
        }

        foreach (var path in new[] { "intimacy.frequency", "intimacy.variety", "intimacy.initiativeBalance", "intimacy.satisfaction" })
        {
            entries.Add(Definition("couple." + path, path, DimensionOwner.Couple, symmetric: true));
        }

        entries.Add(Definition("location.privacy", "privacy", DimensionOwner.Location, symmetric: false));
        foreach (var path in new[] { "clock.minute", "clock.hour", "clock.day" })
        {
            entries.Add(Definition("world." + path, path, DimensionOwner.World, symmetric: false));
        }

        foreach (var path in new[] { "crossingPropensityScale", "tendencyInfluence" })
        {
            entries.Add(Definition("session." + path, path, DimensionOwner.Session, symmetric: true));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Definition(string fullPath, string path, DimensionOwner owner, bool symmetric)
    {
        var label = Humanize(path);
        // ARCHITECTURE-V2 10.1(i): appeal is fixed at genesis; no drift rule may write it. Every other number keeps the
        // standard Effect/Drift/Genesis write set.
        var writable = string.Equals(fullPath, "agent.appeal", StringComparison.Ordinal)
            ? new[] { WriteContext.Effect, WriteContext.Genesis }
            : new[] { WriteContext.Effect, WriteContext.Drift, WriteContext.Genesis };
        var payload = new DimensionDefinition(
            Path: fullPath,
            Owner: owner,
            Type: DimensionType.Number,
            Min: 0m,
            Max: 100m,
            Precision: 2,
            EnumValues: null,
            Symmetric: symmetric,
            Overflow: Overflow.Clamp,
            WritableBy: writable,
            Label: label,
            Help: $"How much {label.ToLowerInvariant()} is in play, from 0 (not at all) to 100 (as much as it gets).",
            Example: "50");

        return new ContentPackEntry(
            CatalogKinds.DimensionDefinition,
            fullPath,
            "Global",
            label,
            $"The {owner} dimension '{fullPath}'.",
            MigrationCommon.Source(new SourceItem("generated", "DATA-MODEL.md", "section 5.1 " + fullPath)),
            MigrationCommon.Serialize(payload));
    }

    private static string Humanize(string path)
    {
        var text = string.Join(' ', path.Split('.'));
        return char.ToUpperInvariant(text[0]) + text[1..];
    }
}
