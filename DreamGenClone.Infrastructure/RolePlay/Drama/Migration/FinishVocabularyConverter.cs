using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// S1 (FINISH-SYSTEM-DESIGN C.1): the finish vocabulary as NINE <c>Vocabulary</c> entries. Six lists are CONVERTED from the
/// legacy tables by this one deterministic converter — the five finish lists (16 + 6 + 8 + 3 + 7 = 40 rows) and the 25
/// positions — and three are authored here (her locations, her registers, the band reading).
/// <para>
/// <b>Why one converter.</b> P9's rule is that a generated artefact is never hand-edited: 65 legacy rows are not
/// transcribed by hand, they are read, validated against the authored metadata, and written. The converter refuses a
/// legacy row whose name the metadata does not know (a silent skip is how a vocabulary loses an entry), refuses a metadata
/// key the database no longer has, and resolves the two archived aliases the legacy name→id migration recorded
/// (<c>Doggy</c> → <c>Doggy Style</c>, <c>Face-to-face sitting</c> → <c>Side-by-Side (Face to Face)</c>). It never writes
/// an <c>RPPositions.Id</c> into the pack: keys are NAMES, which is what stops the live prompt GUID leak
/// <c>POSITION-MATRIX-FIT</c> §A.4 measured.
/// </para>
/// <para>
/// <b>Where the metadata lives.</b> <see cref="FinishOptionMetadata"/> is the single authored table; this converter folds
/// its reading into each option entry's <c>description</c> with a fixed <c>" | "</c> convention, and the storylet
/// generator reads the same table. No schema change, no second copy.
/// </para>
/// </summary>
public static class FinishVocabularyConverter
{
    internal const string FinishLocationsId = "finish-locations";
    internal const string HerLocationsId = "finish-her-locations";
    internal const string HerRegistersId = "finish-her-registers";
    internal const string PositionsId = "finish-positions";
    internal const string FacialId = "finish-facial";
    internal const string ReceptivityId = "finish-receptivity";
    internal const string ControlId = "finish-control";
    internal const string TransitionsId = "finish-transitions";
    internal const string BandsId = "finish-bands";

    /// <summary>The three band edges FINISH-SYSTEM-DESIGN B.6 settles, documented for the editors (a reading, never a rule).</summary>
    internal const decimal BandLowMax = 33m;
    internal const decimal BandMidMin = 34m;
    internal const decimal BandMidMax = 66m;
    internal const decimal BandHighMin = 67m;

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        FinishOptionMetadata.Validate();

        var locations = await ReadAsync(connection, ct,
            "SELECT Name, Description, Category, EscalationTier FROM RPFinishLocations ORDER BY SortOrder, Name",
            static reader => new LegacyRow(reader.GetString(0), reader.GetString(3), $"{reader.GetString(1)}"),
            "RPFinishLocations").ConfigureAwait(false);

        var facial = await ReadAsync(connection, ct,
            "SELECT Name, Description, PhysicalCues, EscalationTier FROM RPFinishFacialTypes ORDER BY SortOrder, Name",
            static reader => new LegacyRow(
                reader.GetString(0),
                reader.GetString(3),
                $"Cues: {reader.GetString(2)} | {reader.GetString(1)}"),
            "RPFinishFacialTypes").ConfigureAwait(false);

        var receptivity = await ReadAsync(connection, ct,
            "SELECT Name, Description, PhysicalCues, NarrativeCue, EscalationTier FROM RPFinishReceptivityLevels ORDER BY SortOrder, Name",
            static reader => new LegacyRow(
                reader.GetString(0),
                reader.GetString(4),
                $"Cues: {reader.GetString(2)} | Narrative: {reader.GetString(3)} | {reader.GetString(1)}"),
            "RPFinishReceptivityLevels").ConfigureAwait(false);

        var control = await ReadAsync(connection, ct,
            "SELECT Name, Description, ExampleDialogue, EscalationTier FROM RPFinishHisControlLevels ORDER BY SortOrder, Name",
            static reader => new LegacyRow(
                reader.GetString(0),
                reader.GetString(3),
                $"Example: {reader.GetString(2)} | {reader.GetString(1)}"),
            "RPFinishHisControlLevels").ConfigureAwait(false);

        var transitions = await ReadAsync(connection, ct,
            "SELECT Name, Description, TransitionText, EscalationTier FROM RPFinishTransitionActions ORDER BY SortOrder, Name",
            static reader => new LegacyRow(
                reader.GetString(0),
                reader.GetString(3),
                $"Transition: {reader.GetString(2)} | {reader.GetString(1)}"),
            "RPFinishTransitionActions").ConfigureAwait(false);

        var positions = await ReadAsync(connection, ct,
            "SELECT Name, ShortDescription, DetailedDescription, EscalationTier FROM RPPositions ORDER BY SortOrder, Name",
            static reader => new LegacyRow(
                reader.GetString(0),
                reader.GetString(3),
                $"{reader.GetString(2)} | {reader.GetString(1)}"),
            "RPPositions").ConfigureAwait(false);

        RequireExactSet(locations, FinishOptionMetadata.InClass(FinishOptionClass.FinishLocation), "RPFinishLocations");
        RequireExactSet(positions, FinishOptionMetadata.InClass(FinishOptionClass.Position), "RPPositions");

        var entries = new List<ContentPackEntry>
        {
            Vocabulary(FinishLocationsId, "Finish locations",
                "Where his finish lands: the 16 legacy locations, converted verbatim, each carrying the option metadata "
                + "(the one willingness surface; FINISH-SYSTEM-DESIGN A.8.1, C.1).",
                OptionEntries(locations, FinishOptionClass.FinishLocation, includeAlias: true)),
            Vocabulary(HerLocationsId, "Her finish locations",
                "Where her climax happened: six authored locations, because hers never existed in the legacy system "
                + "(FINISH-SYSTEM-DESIGN C.5).",
                AuthoredOptions(FinishOptionClass.HerFinishLocation)),
            Vocabulary(HerRegistersId, "Her climax registers",
                "How she met her own climax. A register, not a band and not a receptivity level "
                + "(FINISH-SYSTEM-DESIGN C.5, decision 5).",
                HerRegisters()),
            Vocabulary(PositionsId, "Finish positions",
                "The 25 legacy positions, converted from RPPositions, each carrying the acts that can host it, who "
                + "controls it, whether it is submission-flavoured, its content tier and its hard requirement "
                + "(FINISH-SYSTEM-DESIGN C.5.1, decisions 22-23).",
                OptionEntries(positions, FinishOptionClass.Position, includeAlias: false)),
            Vocabulary(FacialId, "Finish facial states",
                "The visible face at the moment of his finish: the 6 legacy facial types, converted.",
                Converted(facial)),
            Vocabulary(ReceptivityId, "Finish receptivity",
                "How she took his finish: the 8 legacy receptivity levels, converted. Him-side only; her own climax uses "
                + "herRegister instead (FINISH-SYSTEM-DESIGN G.8.1).",
                Converted(receptivity)),
            Vocabulary(ControlId, "Finish control",
                "Who is driving his finish: the 3 legacy control levels, converted, example dialogue verbatim.",
                Converted(control)),
            Vocabulary(TransitionsId, "Finish transitions",
                "The repositioning instruction: the 7 legacy transition actions, converted, TransitionText verbatim.",
                Converted(transitions)),
            Vocabulary(BandsId, "Finish bands",
                "The ONE band partition (FINISH-SYSTEM-DESIGN B.6): a reading for the editors, never a rule. Three "
                + "named bands tile 0-100 with no gap and no overlap, and nothing in the engine branches on a band "
                + "index (DIMENSION-BANDS section 9.4).",
                Bands()),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Vocabulary(
        string listId,
        string title,
        string description,
        IReadOnlyList<VocabularyEntry> entries)
        => new(
            CatalogKinds.Vocabulary,
            listId,
            "Global",
            title,
            description,
            MigrationCommon.Source(new SourceItem("generated", "FINISH-SYSTEM-DESIGN.md", listId)),
            MigrationCommon.Serialize(new Vocabulary(listId, entries)));

    /// <summary>
    /// The converted option entries: the legacy row supplies key, tier label and description, and the authored metadata
    /// supplies the five-block reading that follows it.
    /// </summary>
    private static IReadOnlyList<VocabularyEntry> OptionEntries(
        IReadOnlyList<LegacyRow> rows,
        FinishOptionClass optionClass,
        bool includeAlias)
    {
        var entries = new List<VocabularyEntry>(rows.Count);
        foreach (var row in rows)
        {
            var option = FinishOptionMetadata.Require(optionClass, row.Name);
            entries.Add(new VocabularyEntry(row.Name, row.Tier, row.Description + " | " + MetadataBlock(option, includeAlias)));
        }

        return entries;
    }

    /// <summary>The authored options of a class, in authored order (no legacy row to convert).</summary>
    private static IReadOnlyList<VocabularyEntry> AuthoredOptions(FinishOptionClass optionClass)
    {
        var entries = new List<VocabularyEntry>();
        foreach (var option in FinishOptionMetadata.InClass(optionClass))
        {
            entries.Add(new VocabularyEntry(
                option.Key,
                Label(option),
                option.Landing + " | " + MetadataBlock(option, includeAlias: false)));
        }

        return entries;
    }

    private static string Label(FinishOption option) => option.Class switch
    {
        FinishOptionClass.HerFinishLocation => option.Acts[0],
        _ => TierName(option.Tier),
    };

    private static string TierName(int tier) => tier switch
    {
        1 => "Low",
        2 => "Low",
        3 => "Medium",
        4 => "High",
        _ => "High",
    };

    /// <summary>
    /// The option's metadata, in the fixed <c>" | "</c> convention FINISH-SYSTEM-DESIGN C.1 chose: one field the writer
    /// reads and the editor can grep, with no schema extension.
    /// </summary>
    internal static string MetadataBlock(FinishOption option, bool includeAlias)
    {
        var requirement = option.Requirement;
        var parts = new List<string>
        {
            "Acts: " + string.Join(", ", option.Acts),
            "Control: " + option.Control.ToString().ToLowerInvariant(),
            "Submission: " + (option.SubmissionFlavoured ? "yes" : "no"),
            "Tier: " + option.Tier.ToString(CultureInfo.InvariantCulture),
            requirement is null ? "Requires: nothing" : "Requires: " + requirement,
        };

        if (includeAlias && option.AliasOf is not null)
        {
            parts.Add($"Alias of: {option.AliasOf} (face: '{option.FacialState}')");
        }

        if (FinishOptionMetadata.NeedsAct.Contains(option.Key, StringComparer.Ordinal))
        {
            parts.Add("Unreachable: needs-act (authored in S3, decision 7)");
        }

        return string.Join(" | ", parts);
    }

    private static IReadOnlyList<VocabularyEntry> Converted(IReadOnlyList<LegacyRow> rows)
        => rows
            .Select(row => new VocabularyEntry(row.Name, row.Tier, row.Description))
            .ToList();

    private static IReadOnlyList<VocabularyEntry> HerRegisters() =>
    [
        new("Surprised", "register",
            "It takes her before she has decided to let it. Eyes fly wide, breath catches, hands grab at him; a laugh or a "
            + "startled sound. It arrives early and she has no time to arrange her face."),
        new("Fighting", "register",
            "She fights the crest, not him: holding it back and losing. Jaw set, hands braced, breath held, hips still, "
            + "then the break. She tries to keep it and it takes her anyway."),
        new("Yielding", "register",
            "She stops holding and lets it through. Breath out, body softens, eyes close, hands open. She gives up the "
            + "last of the control and it is a relief."),
        new("Welcoming", "register",
            "She opens to it and meets it. Hips rise, arms open, a free low sound. She is not just receiving it; she is "
            + "in it."),
        new("Demanding", "register",
            "She takes what she wants and says so. Hands pull, voice sharp, hips driving, eyes on his. She asks for more "
            + "and means it."),
        new("Blind", "register",
            "There is no room left for the room. Eyes unfocused or turned up, no name, no language, hands clawing. "
            + "Nothing exists but the crest."),
        new("Undone", "register",
            "It leaves her in pieces. Shaking, tears, cannot speak, holding on, flinching at touch. Afterwards she is not "
            + "put back together yet."),
        new("Unable to Come Down", "register",
            "The aftershocks will not stop. Waves through her, oversensitive, curling away then clinging. It keeps "
            + "breaking over her after the first one."),
    ];

    private static IReadOnlyList<VocabularyEntry> Bands() =>
    [
        new("low", "0-33", $"Low: the dimension reads at or below {Num(BandLowMax)}."),
        new("mid", "34-66", $"Mid: the dimension reads between {Num(BandMidMin)} and {Num(BandMidMax)} inclusive."),
        new("high", "67-100", $"High: the dimension reads at or above {Num(BandHighMin)}."),
    ];

    private static string Num(decimal value) => value.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>
    /// A converted list must be EXACTLY the metadata's options for that class: a row the metadata does not know is a named
    /// failure (never a silent skip) and a metadata key with no row is the same, so the two can never drift apart.
    /// </summary>
    private static void RequireExactSet(
        IReadOnlyList<LegacyRow> rows,
        IReadOnlyList<FinishOption> options,
        string table)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            if (!seen.Add(row.Name))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"FinishVocabularyConverter: {table} has more than one row named '{row.Name}'.");
            }

            if (FinishOptionMetadata.Find(ClassOf(table), row.Name) is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"FinishVocabularyConverter: {table} row '{row.Name}' has no authored metadata. Add it to "
                    + "FinishOptionMetadata with its acts, control, submission flag, tier and requirement.");
            }
        }

        foreach (var option in options)
        {
            if (!seen.Contains(option.Key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"FinishVocabularyConverter: FinishOptionMetadata names '{option.Key}' but {table} has no such row.");
            }
        }
    }

    private static FinishOptionClass ClassOf(string table) => table switch
    {
        "RPFinishLocations" => FinishOptionClass.FinishLocation,
        "RPPositions" => FinishOptionClass.Position,
        _ => throw new ArgumentOutOfRangeException(nameof(table), table, "not an option table."),
    };

    private static async Task<IReadOnlyList<LegacyRow>> ReadAsync(
        SqliteConnection connection,
        CancellationToken ct,
        string sql,
        Func<SqliteDataReader, LegacyRow> read,
        string table)
    {
        var rows = new List<LegacyRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        try
        {
            await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                rows.Add(read(reader));
            }
        }
        catch (SqliteException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"FinishVocabularyConverter: cannot read {table}: {ex.Message}");
        }

        if (rows.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"FinishVocabularyConverter: {table} is empty, so the finish vocabulary would ship incomplete.");
        }

        return rows;
    }

    /// <summary>One converted legacy row: its key, the tier label it carries, and the description parts joined by " | ".</summary>
    private sealed record LegacyRow(string Name, string Tier, string Description);
}
