using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-1 (D): migrates legacy <c>StyleProfiles</c> rows into <c>WritingStyle</c> entries. CONTENT-S2 section 3.13 names
/// the two deterministic ids: <c>style.sultry</c> and <c>style.atmospheric</c>. Deterministic: same rows -> byte-identical
/// payload JSON.
/// </summary>
public static class StyleProfileConverter
{
    // The legacy style profiles carry no perspective / tense / avoid columns; these fields have no legacy source and are
    // set to the Drama defaults for third-person past-tense prose (the persona's first-person voice is a character
    // property, not a style property). See the CP-1 README for the decision record.
    /// <summary>
    /// True when a style directive tells the writer to hold the explicit moment back. That instruction is right at rung 1-3
    /// and wrong at rung 4-5, where the moment IS the scene; the converter swaps it there (iteration 8).
    /// </summary>
    private static bool MentionsDeferringTheAct(string directive)
        => directive.Contains("before anything explicit", StringComparison.OrdinalIgnoreCase)
            || directive.Contains("let desire accumulate", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The directive that replaces a deferring rule at rung 4/5: the opposite instruction, in the same voice - the act is
    /// the scene, plainly, and the sensory detail stays.
    /// </summary>
    private static string ExplicitDirectiveFor(int rung)
        => rung >= 5
            ? "Do not defer the act: rung 5 is the act itself, in the plainest words, sustained and unfaded - no cut away, "
                + "no closing the door, and the sensory detail carried through it."
            : "Do not defer the act: at rung 4 the explicit moment is the scene's purpose, so deliver it plainly - do not "
                + "fade, do not cut away - and keep the sensory detail running through it.";

    private const string Perspective = "third";
    private const string Tense = "past";

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var rows = await LoadAsync(connection, ct).ConfigureAwait(false);
        var entries = new List<ContentPackEntry>(rows.Count);
        foreach (var row in rows)
        {
            entries.Add(ConvertRow(row));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private sealed record StyleRow(
        string Id,
        string Name,
        string Description,
        string RuleOfThumb,
        string ImmersionDirective,
        string ActionDirective);

    private static async Task<List<StyleRow>> LoadAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rows = new List<StyleRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Description, RuleOfThumb, ImmersionDirective, ActionDirective
            FROM StyleProfiles
            ORDER BY Id
            """;
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            rows.Add(new StyleRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5)));
        }

        return rows;
    }

    private static ContentPackEntry ConvertRow(StyleRow row)
    {
        if (string.IsNullOrWhiteSpace(row.Name))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"StyleProfileConverter: StyleProfiles#{row.Id} has an empty Name.");
        }

        // The prose directives are the style's rules of thumb plus its writing-instruction columns, in order.
        var directives = new List<string>();
        AppendNonEmpty(directives, row.RuleOfThumb);
        AppendNonEmpty(directives, row.ImmersionDirective);
        AppendNonEmpty(directives, RemoveClockInstruction(row.ActionDirective));

        if (directives.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"StyleProfileConverter: StyleProfiles#{row.Id} ('{row.Name}') has no prose directives (RuleOfThumb, ImmersionDirective, ActionDirective are all empty).");
        }

        // --- Rung-aware style (iteration 8). ---
        // A style rule written for the whole night can contradict a high rung: the sultry rule of thumb is "Favor
        // atmosphere, tension, and sensory detail over speed. Let desire accumulate before anything explicit happens.",
        // which is right at rung 1-3 and is the OPPOSITE of what a rung-4/5 scene is for. The prompt builders deliver the
        // style per rung, so the sets are authored here: below rung 4 the style's own wording (unchanged), at rung 4/5
        // the same directives with the "before anything explicit happens" rule REPLACED by the explicit one.
        var directivesByRung = new SortedDictionary<int, IReadOnlyList<string>>();
        var rung4 = new List<string>();
        var rung5 = new List<string>();
        var replaced = false;
        foreach (var directive in directives)
        {
            if (MentionsDeferringTheAct(directive))
            {
                rung4.Add(ExplicitDirectiveFor(4));
                rung5.Add(ExplicitDirectiveFor(5));
                replaced = true;
                continue;
            }

            rung4.Add(directive);
            rung5.Add(directive);
        }

        if (replaced)
        {
            directivesByRung[4] = rung4;
            directivesByRung[5] = rung5;
        }

        var payload = new WritingStyle(
            directives,
            Perspective,
            Tense,
            Avoid: [],
            directivesByRung.Count > 0 ? directivesByRung : null);

        return new ContentPackEntry(
            CatalogKinds.WritingStyle,
            $"style.{MigrationCommon.Kebab(row.Name)}",
            "Global",
            row.Name,
            row.Description,
            MigrationCommon.Source(MigrationCommon.Legacy("StyleProfiles", row.Id)),
            MigrationCommon.Serialize(payload));
    }

    private static void AppendNonEmpty(List<string> target, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            target.Add(value);
        }
    }

    /// <summary>
    /// A5-08 / ARCHITECTURE-V2 section 12.3: a Drama style is voice + rung heat, and pace belongs to the Contract — the
    /// engine owns the clock. The legacy <c>ActionDirective</c> was written for the RP path, where a tempo layer owns
    /// pacing, and Sultry's says "advance time when appropriate". Carried verbatim into a Drama prompt it contradicts
    /// the same prompt's contract ("Pace: steady; do not jump forward in time inside this moment"), and the writer
    /// obeyed the style: in session 4b0f8da4 the party ended by 19:33. The clock instruction is therefore removed at
    /// conversion; this is Drama-only, so the legacy RP path still reads its row unchanged.
    /// </summary>
    private static string RemoveClockInstruction(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        // Clause-level removal, longest form first, so the surrounding instruction survives: "Move between locations,
        // advance time when appropriate, escalate the dynamic" becomes "Move between locations, escalate the dynamic".
        var cleaned = value;
        foreach (var instruction in ClockInstructions)
        {
            cleaned = cleaned.Replace(instruction, string.Empty, StringComparison.Ordinal);
        }

        return cleaned.Trim();
    }

    /// <summary>
    /// The clock/elapsed-time instructions a legacy style may carry. A style that becomes empty once they are removed is
    /// dropped rather than emitted as a blank directive.
    /// </summary>
    private static readonly string[] ClockInstructions =
    [
        "advance time when appropriate, ",
        ", advance time when appropriate",
        "advance time when appropriate",
    ];
}
