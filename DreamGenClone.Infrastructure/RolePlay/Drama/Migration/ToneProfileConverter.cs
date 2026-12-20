using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-1 (D): migrates legacy <c>ToneProfiles</c> rows into <c>IntensityRung</c> entries and attaches the six legacy
/// <c>PhaseRuleOfThumb</c> rows to rungs through CONTENT-S2 section 3.8's fixed phase -> rung map. Every directive is
/// copied verbatim; the phase-offset columns are dropped. Deterministic: same rows -> byte-identical payload JSON.
/// </summary>
public static class ToneProfileConverter
{
    // CONTENT-S2 3.8: tone profile name -> (rung number, explicit-dialogue ceiling, image narrative phase). Keyed by
    // the legacy Name, which is the IntensityLadder label ("Emotional" ... "Hardcore"). The ceiling is D-437's ruled
    // X map (1=X0, 2=X1, 3=X1, 4=X2, 5=X3), authored per rung so the pack states it and no code literal stands in.
    private static readonly IReadOnlyDictionary<string, (int Rung, int SpeechExplicitnessCeiling, string ImageNarrativePhase)> RungByProfile =
        new SortedDictionary<string, (int, int, string)>(StringComparer.Ordinal)
        {
            ["Emotional"] = (1, 0, "BuildUp"),
            ["Suggestive"] = (2, 1, "Committed"),
            ["Sensual"] = (3, 1, "Approaching"),
            ["Erotic"] = (4, 2, "Climax"),
            ["Hardcore"] = (5, 3, "Climax"),
        };

    // CONTENT-S2 3.8: legacy phase -> rung. Opening -> 1, BuildUp -> 2, Committed -> 3, Approaching -> 4, Climax -> 5,
    // Reset -> 1. Used to attach rules of thumb to rungs.
    private static readonly IReadOnlyDictionary<string, int> RungByPhase =
        new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["Opening"] = 1,
            ["BuildUp"] = 2,
            ["Committed"] = 3,
            ["Approaching"] = 4,
            ["Climax"] = 5,
            ["Reset"] = 1,
        };

    private static readonly string[] PhaseOrder =
    [
        "Opening", "BuildUp", "Committed", "Approaching", "Climax", "Reset",
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var rules = await LoadRulesOfThumbAsync(connection, ct).ConfigureAwait(false);
        var profiles = await LoadProfilesAsync(connection, ct).ConfigureAwait(false);

        var entries = new List<ContentPackEntry>(profiles.Count);
        foreach (var profile in profiles)
        {
            entries.Add(ConvertProfile(profile, rules));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private sealed record ToneRow(
        string Id,
        string Name,
        string Description,
        string ProseStyleDirective,
        string VoiceDirective,
        string ToneDirective,
        string FocusDirective,
        string HeatLevelDirective);

    private sealed record RuleRow(string Id, string Phase, string Text);

    private static async Task<List<ToneRow>> LoadProfilesAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rows = new List<ToneRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Description, ProseStyleDirective, VoiceDirective, ToneDirective, FocusDirective, HeatLevelDirective
            FROM ToneProfiles
            ORDER BY Id
            """;
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            rows.Add(new ToneRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7)));
        }

        return rows;
    }

    private static async Task<SortedDictionary<string, RuleRow>> LoadRulesOfThumbAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rules = new SortedDictionary<string, RuleRow>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Phase, RuleOfThumbText FROM PhaseRuleOfThumb ORDER BY Id";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var rule = new RuleRow(reader.GetString(0), reader.GetString(1), reader.GetString(2));
            rules[rule.Phase] = rule;
        }

        return rules;
    }

    private static ContentPackEntry ConvertProfile(ToneRow profile, SortedDictionary<string, RuleRow> rules)
    {
        if (!RungByProfile.TryGetValue(profile.Name, out var spec))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"ToneProfileConverter: unknown tone profile '{profile.Name}' (ToneProfiles#{profile.Id}); expected one of Emotional, Suggestive, Sensual, Erotic, Hardcore.");
        }

        var rulesOfThumb = new List<string>();
        var sources = new List<SourceItem>
        {
            MigrationCommon.Legacy("ToneProfiles", profile.Id, $"rung {spec.Rung}"),
        };

        foreach (var phase in PhaseOrder)
        {
            if (RungByPhase[phase] != spec.Rung)
            {
                continue;
            }

            if (!rules.TryGetValue(phase, out var rule))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"ToneProfileConverter: PhaseRuleOfThumb row for phase '{phase}' is missing (rung {spec.Rung} requires it).");
            }

            rulesOfThumb.Add(rule.Text);
            sources.Add(MigrationCommon.Legacy("PhaseRuleOfThumb", rule.Id, phase));
        }

        // The legacy tone profile has five writing directives (prose, voice, tone, focus, heat). The Drama rung adds a
        // sixth "scene" directive that has no dedicated legacy column; it is the tone profile's Description, the scene-level
        // direction for the rung (CONTENT-MIGRATION-PLAN section 3 "scene, prose, voice, tone, focus, heat directives").
        var payload = new IntensityRung(
            spec.Rung,
            profile.Name,
            new IntensityDirectives(
                Scene: profile.Description,
                Prose: profile.ProseStyleDirective,
                Voice: profile.VoiceDirective,
                Tone: profile.ToneDirective,
                Focus: profile.FocusDirective,
                Heat: profile.HeatLevelDirective),
            rulesOfThumb,
            Avoid: [],
            ImageNarrativePhase: spec.ImageNarrativePhase,
            SpeechExplicitnessCeiling: spec.SpeechExplicitnessCeiling);

        return new ContentPackEntry(
            CatalogKinds.IntensityRung,
            $"rung.{spec.Rung}",
            "Global",
            profile.Name,
            profile.Description,
            MigrationCommon.Source(sources.ToArray()),
            MigrationCommon.Serialize(payload));
    }
}
