using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-4: converts the five legacy theme families that still carry phase guidance into theme situations. Each family's
/// five phase-guidance rows become five storylets whose contracts carry the concrete concepts of BuildUp, Committed,
/// Approaching, Climax and Reset; the phase names themselves are not carried, eligibility is decided by the character's
/// state and the theme's own prior facts, and every storylet has an owner, roles, a check, and consequences.
/// <para>
/// THEME-MODEL MIGRATION (2026-11-24): the model's other four themes (<c>affair</c>, <c>fling</c>, <c>competition</c>,
/// <c>collection</c>) are newer than the legacy library, so they carry their own spark and acts and have no phase guidance
/// to convert. The three families that were never themes are no longer registered: <c>public-facade-exhibition</c> (the
/// combo), <c>public-discovery</c> (the branch) and <c>brief-disappearance</c> (a mode of theme 2). Their chain entries
/// are gone; their ACTS are not — see <see cref="ThemeFocusActConverter"/>.
/// </para>
/// <para>
/// The conversion deliberately reads only the registered <see cref="ThemeConversionCatalog"/> families. The legacy
/// library holds version siblings and combinations; carrying all of them would duplicate the same concepts and make
/// the tendency weights fight themselves. The chosen version and the deliberately dropped siblings are recorded in each
/// entry's provenance.
/// </para>
/// </summary>
public static class ThemeStoryletConverter
{
    private static readonly string[] ExpectedPhases = ["BuildUp", "Committed", "Approaching", "Climax", "Reset"];

    private sealed record ThemeRow(string Id, string Label, string Description, bool IsEnabled);

    private sealed record PhaseRow(string ThemeId, string Phase, string GuidanceText, string DirectiveText);

    private sealed record NoteRow(string ThemeId, string Section, string Text);

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var entries = new List<ContentPackEntry>();
        foreach (var spec in ThemeConversionCatalog.All)
        {
            var source = await LoadSourceAsync(connection, spec, ct).ConfigureAwait(false);
            entries.AddRange(BuildStorylets(spec, source));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private sealed record ThemeSource(
        ThemeRow Theme,
        IReadOnlyDictionary<string, PhaseRow> Phases,
        IReadOnlyList<NoteRow> Notes);

    private static async Task<ThemeSource> LoadSourceAsync(
        SqliteConnection connection,
        ThemeConversionSpec spec,
        CancellationToken ct)
    {
        ThemeRow? theme = null;
        await using (var select = connection.CreateCommand())
        {
            select.CommandText = "SELECT Id, Label, Description, IsEnabled FROM RPThemes WHERE Id = $id;";
            select.Parameters.AddWithValue("$id", spec.SourceThemeId);
            await using var reader = await select.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                theme = new ThemeRow(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetInt32(3) != 0);
            }
        }

        if (theme is null)
        {
            throw ConfigError(
                $"the source theme '{spec.SourceThemeId}' for family '{spec.Family}' was not found.");
        }

        if (!theme.IsEnabled)
        {
            throw ConfigError(
                $"the source theme '{spec.SourceThemeId}' for family '{spec.Family}' is disabled; the conversion "
                + "uses an enabled version, never a switched-off one.");
        }

        var phases = new SortedDictionary<string, PhaseRow>(StringComparer.Ordinal);
        await using (var select = connection.CreateCommand())
        {
            select.CommandText =
                "SELECT ThemeId, Phase, GuidanceText, DirectiveText FROM RPThemePhaseGuidance WHERE ThemeId = $id;";
            select.Parameters.AddWithValue("$id", spec.SourceThemeId);
            await using var reader = await select.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var row = new PhaseRow(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
                if (!phases.TryAdd(row.Phase, row))
                {
                    throw ConfigError(
                        $"theme '{spec.SourceThemeId}' has more than one '{row.Phase}' guidance row.");
                }
            }
        }

        foreach (var phase in ExpectedPhases)
        {
            if (!phases.ContainsKey(phase))
            {
                throw ConfigError(
                    $"theme '{spec.SourceThemeId}' has no '{phase}' guidance row; the five phase concepts are the "
                    + "source of this conversion.");
            }
        }

        var notes = new List<NoteRow>();
        await using (var select = connection.CreateCommand())
        {
            select.CommandText =
                "SELECT ThemeId, Section, Text FROM RPThemeAIGuidanceNotes WHERE ThemeId = $id ORDER BY Section, SortOrder;";
            select.Parameters.AddWithValue("$id", spec.SourceThemeId);
            await using var reader = await select.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                notes.Add(new NoteRow(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
            }
        }

        return new ThemeSource(theme, phases, notes);
    }

    private static IReadOnlyList<ContentPackEntry> BuildStorylets(ThemeConversionSpec spec, ThemeSource source)
    {
        var hardConstraints = ClausesFor(source.Notes, "HardConstraint");
        var keyElements = ClausesFor(source.Notes, "KeyScenarioElement");
        var interactions = ClausesFor(source.Notes, "InteractionDynamics");
        var avoidances = ProhibitionsFor(source.Notes);

        var storylets = new List<ContentPackEntry>(ExpectedPhases.Length);
        for (var i = 0; i < ExpectedPhases.Length; i++)
        {
            var stage = spec.Stages[i];
            var phase = source.Phases[ExpectedPhases[i]];
            var conceptText = string.IsNullOrWhiteSpace(phase.DirectiveText)
                ? phase.GuidanceText
                : phase.DirectiveText;

            var mustInclude = new List<string>();
            if (stage.CuratedConcepts is { Count: > 0 } curated)
            {
                mustInclude.AddRange(curated);
            }
            else
            {
                mustInclude.AddRange(ThemeConceptText.ExtractClauses(conceptText, 8));
            }

            AddDistributed(mustInclude, hardConstraints, i);
            AddDistributed(mustInclude, keyElements, i);
            AddDistributed(mustInclude, interactions, i);
            mustInclude = Dedupe(mustInclude, 12);

            if (mustInclude.Count == 0)
            {
                throw ConfigError(
                    $"theme '{spec.SourceThemeId}' stage '{stage.Code}' produced no concept clauses; the guidance row "
                    + "cannot be carried as an empty contract.");
            }

            var mustNot = Dedupe([.. spec.MustNot, .. avoidances], 12);
            var title = spec.Label + ": " + stage.Title;
            var description = stage.Title + " - " + spec.Description;
            var landsEffects = Effects(spec, stage);

            var payload = new Storylet(
                Initiator: new StoryletInitiator(spec.Initiator, null),
                Intention: new StoryletIntention(
                    spec.IntentionPredicate + " >= 0",
                    spec.IntentionPredicate),
                Roles: spec.Roles.Select((role, order) => new StoryletRole(role, "true", true, order)).ToList(),
                Preconditions: Preconditions(spec, i),
                Interest: Interest(i),
                Tags: [spec.Tag, "content:theme", AgendaTag(spec.Family)],
                Checks:
                [
                    new StoryletCheck(
                        "beat",
                        spec.OutcomeClass,
                        spec.Initiator,
                        spec.Propensity,
                        [
                            new StoryletOutcome(
                                "lands",
                                landsEffects,
                                new OutcomeContract([stage.Title], []),
                                false),
                            new StoryletOutcome(
                                "falls-flat",
                                [
                                    // W3: a theme beat that fell flat is still an event. The refusal names the actor, the
                                    // counterpart and the exact stage, so the arcs see a failed advance instead of silence.
                                    $"fact('advance-refused', {{a: {spec.Initiator}, b: {Counterpart(spec)}, "
                                    + $"beat: 'theme:{spec.Family}:{stage.Code}'}}, channel: 'Private')",
                                    $"add(agent({spec.Initiator}).affect.tension, 3)",
                                    $"add(agent({spec.Initiator}).affect.confidence, -1)",
                                ],
                                // The branch states the decision the dice made, in wording that agrees with the class
                                // clause the contract builder writes (BranchWording): only an attempt class says the
                                // attempt is made and goes nowhere; Perception and Presence say their own decision.
                                // Live DRAMA-VER-001: "the moment does not land" was satisfied by writing no attempt at
                                // all, so the attempt classes keep the attempt wording.
                                new OutcomeContract(
                                    [BranchWording.FallsFlatMustInclude(spec.OutcomeClass, landsEffects, IntensityBand(i).Min)],
                                    []),
                                false),
                        ]),
                ],
                Effects: [],
                Contract: new StoryletContract(
                    mustInclude,
                    mustNot,
                    "Stop when the moment has passed.",
                    []),
                Tempo: i == 4 ? "tempo.linger" : "tempo.steady",
                Duration: i == 4 ? new MinuteRange(10, 20) : new MinuteRange(15, 30),
                Gap: new MinuteRange(0, 0),
                IntensityBand: IntensityBand(i),
                Cooldown: new StoryletCooldown(null, i switch { 4 => 6, _ => 3 }, new StoryletScope()),
                Milestones: [],
                ClosesBasins: null,
                // THEMES-IGNITE (2026-11-21): the family's class, this entry's stage, and the additive condition a
                // transforming theme's mid-scene ignition puts on the scene. They are generated, never hand written.
                ThemeClass: spec.ThemeClass,
                ThemeStage: stage.Code,
                ThemeCondition: spec.IgnitionCondition);

            storylets.Add(new ContentPackEntry(
                CatalogKinds.Storylet,
                "theme." + spec.Family + "." + stage.Code,
                "Global",
                title,
                description,
                Source(spec, phase),
                MigrationCommon.Serialize(payload)));
        }

        return storylets;
    }

    private static string Preconditions(ThemeConversionSpec spec, int stageIndex)
    {
        var location = spec.LocationPreconditions[stageIndex];
        var state = "(" + spec.StatePredicate + ")";
        if (stageIndex == 0)
        {
            // SPARK PRESENCE FIX (2026-11-24): a family whose spark stage declares no location clause (the cast is the
            // capability gate's business, not the spark's) keeps the state gate alone; the old code would have produced
            // a leading " and ".
            return string.IsNullOrWhiteSpace(location) ? state : location + " and " + state;
        }

        var previous = ThemeConversionCatalog.StageCodes[stageIndex - 1];
        var prior = $"exists(fact('{ThemeConversionCatalog.ThemeStepFactTypeId}', "
            + $"{{a: wife, b: other, theme: '{spec.Family}', code: '{previous}'}}))";
        return location + " and " + state + " and " + prior;
    }

    private static IReadOnlyList<string> Effects(ThemeConversionSpec spec, ThemeStageSpec stage)
    {
        var effects = new List<string>
        {
            $"fact('{ThemeConversionCatalog.ThemeStepFactTypeId}', "
            + $"{{a: wife, b: other, theme: '{spec.Family}', code: '{stage.Code}'}}, channel: 'Private')",
        };

        if (!string.IsNullOrWhiteSpace(stage.FactExpression))
        {
            effects.Add(stage.FactExpression);
        }

        // THEME-MODEL MIGRATION (2026-11-24): the conversion no longer writes `hides-knows`. That fact was the retired
        // discovery theme's reset ("he knows and behaves as though he does not"); in the model the husband's knowing is a
        // state the acts write (publicfacade.pretends, humiliate.told-blind), never a chain reset of a theme that is not a
        // theme. The discovery branch's own acts carry it.
        if (!string.IsNullOrWhiteSpace(stage.Movement))
        {
            effects.Add(stage.Movement);
        }

        if (string.Equals(stage.Code, "after", StringComparison.Ordinal))
        {
            effects.Add($"add({spec.PrimaryDimension}, -2)");
            effects.Add("add(agent(wife).affect.guilt, 3)");
            effects.Add("add(agent(husband).affect.tension, 3)");
        }
        else
        {
            effects.Add($"add({spec.PrimaryDimension}, 4)");
            effects.Add($"add({spec.SecondaryDimension}, 2)");
        }

        return effects;
    }

    /// <summary>The principal a failed theme attempt was made with: the wife partners the other man or her husband,
    /// and both men partner the wife. It carries the roles the refusal record needs next to the initiating role.</summary>
    private static string Counterpart(ThemeConversionSpec spec)
        => string.Equals(spec.Initiator, "wife", StringComparison.Ordinal) ? "other" : "wife";

    private static string Interest(int stageIndex)
        => stageIndex switch
        {
            0 or 1 => "7",
            2 or 3 => "8",
            _ => "5",
        };

    private static string AgendaTag(string family)
        => family switch
        {
            "exhibitionism" => "agenda:attention-seeking",
            "public-facade" => "agenda:conceal",
            "threesome-exclusion" => "agenda:encourage",
            "stag-vixen" => "agenda:encourage",
            "wife-reawakening" => "agenda:pursue",
            _ => throw ConfigError($"no agenda tag is registered for theme family '{family}'."),
        };

    private static IntensityBand IntensityBand(int stageIndex)
        => stageIndex switch
        {
            0 => new IntensityBand(1, 3),
            1 => new IntensityBand(2, 4),
            2 or 3 => new IntensityBand(3, 5),
            _ => new IntensityBand(1, 3),
        };

    private static string Source(ThemeConversionSpec spec, PhaseRow phase)
    {
        var deduped = string.Join(", ", spec.DedupedFrom);
        return MigrationCommon.Source(
            new SourceItem(
                "legacy",
                "RPThemes#" + spec.SourceThemeId,
                "family " + spec.Family + "; used from " + deduped),
            new SourceItem(
                "legacy",
                "RPThemePhaseGuidance#" + spec.SourceThemeId,
                phase.Phase + " concepts"),
            new SourceItem(
                "legacy",
                "RPThemeAIGuidanceNotes#" + spec.SourceThemeId,
                "hard constraints, key elements, interaction dynamics and avoidances"),
            new SourceItem("generated", "theme-conversion", "CONTENT-MIGRATION-PLAN 4.1 no-script rules"));
    }

    private static IReadOnlyList<string> ClausesFor(IReadOnlyList<NoteRow> notes, string section)
    {
        var clauses = new List<string>();
        foreach (var note in notes)
        {
            if (string.Equals(note.Section, section, StringComparison.Ordinal))
            {
                clauses.AddRange(ThemeConceptText.ExtractClauses(note.Text, 3));
            }
        }

        return Dedupe(clauses, 24);
    }

    private static IReadOnlyList<string> ProhibitionsFor(IReadOnlyList<NoteRow> notes)
    {
        var texts = new List<string>();
        foreach (var note in notes)
        {
            if (string.Equals(note.Section, "Avoidance", StringComparison.Ordinal)
                || string.Equals(note.Section, "HardConstraint", StringComparison.Ordinal))
            {
                texts.Add(note.Text);
            }
        }

        return ThemeConceptText.ExtractProhibitions(texts, 8);
    }

    private static void AddDistributed(List<string> target, IReadOnlyList<string> source, int index)
    {
        if (source.Count == 0)
        {
            return;
        }

        target.Add(source[index % source.Count]);
    }

    private static List<string> Dedupe(IEnumerable<string> clauses, int max)
    {
        var result = new List<string>(max);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var clause in clauses)
        {
            if (string.IsNullOrWhiteSpace(clause))
            {
                continue;
            }

            var key = new string(clause.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            if (key.Length == 0 || !seen.Add(key))
            {
                continue;
            }

            result.Add(clause);
            if (result.Count >= max)
            {
                break;
            }
        }

        return result;
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", "ThemeStorylet: " + reason);
}
