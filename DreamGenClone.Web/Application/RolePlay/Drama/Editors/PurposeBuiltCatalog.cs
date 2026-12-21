using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>One storylet the editor can label and link to (never by raw id in prose).</summary>
public sealed record StoryletChoice(string EntryId, string Title, Storylet Payload);

/// <summary>One arc recognizer the editor can label, link to, and read milestones and basins from.</summary>
public sealed record RecognizerChoice(string EntryId, string Title, ArcRecognizer Payload);

/// <summary>One tendency bundle the editor can label and link to.</summary>
public sealed record TendencyChoice(string EntryId, string Title, TendencyBundle Payload);

/// <summary>One intensity rung's number and operator-facing label.</summary>
public sealed record RungChoice(int Rung, string Label);

/// <summary>One fact type the editor can label and read declared arguments from.</summary>
public sealed record FactTypeChoice(string EntryId, string Title, FactType Payload);

/// <summary>One dimension the preset range editor can label, group, and explain.</summary>
public sealed record DimensionChoice(string EntryId, string Title, string Path, string Label, string Help);

/// <summary>One character preset the definition editor offers for a layer.</summary>
public sealed record PresetChoice(string EntryId, string Title, PresetLayer Layer, IReadOnlyList<string> Roles);

/// <summary>
/// One basin key a storylet may close (<c>&lt;recognizerId&gt;:&lt;basinId&gt;</c>, or <c>:unnamed</c>) with the labels
/// the picker shows instead of the key (DATA-MODEL 3.2 <c>Storylet.closesBasins</c>).
/// </summary>
public sealed record BasinChoice(string Key, string RecognizerTitle, string BasinId, string Label, string Ending);

/// <summary>One milestone a storylet may record, labelled with its recognizer.</summary>
public sealed record MilestoneChoice(string RecognizerId, string MilestoneId, string Label);

/// <summary>One role's agenda tags, so a storylet tag can say which agendas it carries.</summary>
public sealed record AgendaRole(string RoleId, string Title, IReadOnlyList<string> AgendaTags);

/// <summary>A storylet carrying one tag, for the tag term table's count and links.</summary>
public sealed record TaggedStorylet(string EntryId, string Title);

/// <summary>A tendency bundle that weights one tag, with the multiplier it applies.</summary>
public sealed record TendencyWeightTerm(string EntryId, string Title, decimal Weight);

/// <summary>Everything the Tag card knows about one storylet tag (EDITORS-S2 section 3.3: a tag's storylets, and its bias).</summary>
public sealed record StoryletTagTerm(
    string Tag,
    IReadOnlyList<TaggedStorylet> Storylets,
    IReadOnlyList<TendencyWeightTerm> Tendencies,
    IReadOnlyList<string> AgendaRoles);

/// <summary>One declared fact argument, so a stated fact can render one control per argument.</summary>
public sealed record FactArgumentChoice(string Name, FactArgType Type, bool Required);

/// <summary>The engine's tendency influence cap and the version it was read from.</summary>
public sealed record EngineTendencyCap(decimal Cap, int Version);

/// <summary>
/// B-170 T-S2-51/52: the catalog reads the purpose-built editors need beyond the descriptor framework — the entries a
/// picker or dependent control lists, the labels for basin and milestone keys, the tag terms, and the entry load the
/// screen performs. Every read fails fast with a named diagnostic; nothing substitutes a missing or malformed entry.
/// </summary>
public static class PurposeBuiltCatalog
{
    /// <summary>The seeded engine-settings entry whose tendency cap a session resolves.</summary>
    public const string EngineEntryId = "engine";

    /// <summary>
    /// Loads a purpose-built editor's document: an existing entry by id (in the stated scope when one is given, else the
    /// catalog's current version), or a new entry started from a seeded template. Mirrors the framework host's rules.
    /// </summary>
    public static async Task<DramaEditorModel> LoadModelAsync(
        IDramaCatalogStore store,
        string kind,
        string? entryId,
        string? templateEntryId,
        string scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var descriptor = DramaKindDescriptors.Get(kind);

        if (!string.IsNullOrEmpty(entryId))
        {
            return DramaEditorModel.ForExisting(descriptor, await LoadExistingAsync(store, kind, entryId, scope, cancellationToken));
        }

        if (string.IsNullOrEmpty(templateEntryId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{kind}', Field='template': a new entry needs a template entry id.");
        }

        if (string.IsNullOrEmpty(scope))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{kind}', Field='scope': a new entry needs a scope.");
        }

        var template = await store.GetCurrentAsync(kind, templateEntryId, cancellationToken);
        if (template is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{kind}', EntryId='{templateEntryId}': the template entry does not exist.");
        }

        return DramaEditorModel.ForNew(descriptor, template, scope);
    }

    /// <summary>
    /// The active entries of one kind the editor lists, resolving a scenario scope over the global one exactly as the
    /// runtime resolver does (a scenario entry wins for the same entry id; A-20).
    /// </summary>
    public static async Task<IReadOnlyList<DramaCatalogEntry>> ActiveAsync(
        IDramaCatalogStore store,
        string kind,
        string scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (string.IsNullOrEmpty(kind))
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", "Field='kind': a catalog read needs a kind.");
        }

        if (string.IsNullOrEmpty(scope))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{kind}', Field='scope': a catalog read needs a scope.");
        }

        if (!scope.StartsWith("Scenario:", StringComparison.Ordinal))
        {
            return await store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken);
        }

        var merged = new Dictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in await store.QueryAsync(kind, "Global", DramaCatalogStatus.Active, cancellationToken))
        {
            merged[entry.EntryId] = entry;
        }

        foreach (var entry in await store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken))
        {
            merged[entry.EntryId] = entry;
        }

        return Order(merged.Values);
    }

    /// <summary>The storylets behind the tag card (payloads and titles).</summary>
    public static IReadOnlyList<StoryletChoice> Storylets(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var choices = new List<StoryletChoice>(entries.Count);
        foreach (var entry in entries)
        {
            choices.Add(new StoryletChoice(entry.EntryId, entry.Title, Payload<Storylet>(entry)));
        }

        return choices;
    }

    /// <summary>The recognizers behind the storylet milestone card and the basin pickers.</summary>
    public static IReadOnlyList<RecognizerChoice> Recognizers(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var choices = new List<RecognizerChoice>(entries.Count);
        foreach (var entry in entries)
        {
            choices.Add(new RecognizerChoice(entry.EntryId, entry.Title, Payload<ArcRecognizer>(entry)));
        }

        return choices;
    }

    /// <summary>The tendency bundles behind the tag term table and the tendency cap line.</summary>
    public static IReadOnlyList<TendencyChoice> Tendencies(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var choices = new List<TendencyChoice>(entries.Count);
        foreach (var entry in entries)
        {
            choices.Add(new TendencyChoice(entry.EntryId, entry.Title, Payload<TendencyBundle>(entry)));
        }

        return choices;
    }

    /// <summary>The intensity rungs whose labels annotate a storylet's intensity band.</summary>
    public static IReadOnlyList<RungChoice> Rungs(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var rungs = new List<RungChoice>(entries.Count);
        foreach (var entry in entries)
        {
            var payload = Payload<IntensityRung>(entry);
            rungs.Add(new RungChoice(payload.Rung, payload.Label));
        }

        rungs.Sort((left, right) => left.Rung.CompareTo(right.Rung));
        return rungs;
    }

    /// <summary>The fact types a stated fact or a milestone pattern can name.</summary>
    public static IReadOnlyList<FactTypeChoice> FactTypes(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var choices = new List<FactTypeChoice>(entries.Count);
        foreach (var entry in entries)
        {
            choices.Add(new FactTypeChoice(entry.EntryId, entry.Title, Payload<FactType>(entry)));
        }

        return choices;
    }

    /// <summary>The dimensions the preset range editor groups by registry group and explains per row.</summary>
    public static IReadOnlyList<DimensionChoice> Dimensions(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var choices = new List<DimensionChoice>(entries.Count);
        foreach (var entry in entries)
        {
            var payload = Payload<DimensionDefinition>(entry);
            choices.Add(new DimensionChoice(entry.EntryId, entry.Title, payload.Path, payload.Label, payload.Help));
        }

        choices.Sort((left, right) => string.CompareOrdinal(left.Path, right.Path));
        return choices;
    }

    /// <summary>The role agendas a storylet tag can carry (RoleDefinition.agendaTags).</summary>
    public static IReadOnlyList<AgendaRole> AgendaRoles(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var roles = new List<AgendaRole>(entries.Count);
        foreach (var entry in entries)
        {
            var payload = Payload<RoleDefinition>(entry);
            roles.Add(new AgendaRole(payload.RoleId, entry.Title, payload.AgendaTags));
        }

        return roles;
    }

    /// <summary>The character presets, with the layer each one belongs to.</summary>
    public static IReadOnlyList<PresetChoice> Presets(IReadOnlyList<DramaCatalogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var presets = new List<PresetChoice>(entries.Count);
        foreach (var entry in entries)
        {
            var payload = Payload<CharacterPreset>(entry);
            presets.Add(new PresetChoice(entry.EntryId, entry.Title, payload.Layer, payload.Roles));
        }

        return presets;
    }

    /// <summary>
    /// The presets the definition editor offers for one layer. A preset for another layer is never offered, so the picker
    /// cannot produce an option the layer cannot use (B-193 4: one preset per layer).
    /// </summary>
    public static IReadOnlyList<PresetChoice> PresetsForLayer(IReadOnlyList<DramaCatalogEntry> entries, PresetLayer layer)
    {
        var all = Presets(entries);
        var forLayer = new List<PresetChoice>();
        foreach (var preset in all)
        {
            if (preset.Layer == layer)
            {
                forLayer.Add(preset);
            }
        }

        return forLayer;
    }

    /// <summary>
    /// Every basin key a closing storylet can name: each named basin (<c>&lt;recognizerId&gt;:&lt;basinId&gt;</c>) plus the
    /// recognizer's required unnamed basin (<c>&lt;recognizerId&gt;:unnamed</c>).
    /// </summary>
    public static IReadOnlyList<BasinChoice> Basins(IReadOnlyList<RecognizerChoice> recognizers)
    {
        ArgumentNullException.ThrowIfNull(recognizers);
        var basins = new List<BasinChoice>();
        foreach (var recognizer in recognizers)
        {
            foreach (var basin in recognizer.Payload.Basins)
            {
                basins.Add(new BasinChoice(
                    recognizer.EntryId + ":" + basin.Id,
                    recognizer.Title,
                    basin.Id,
                    recognizer.Title + " — " + basin.Label,
                    basin.Ending));
            }

            var unnamed = recognizer.Payload.UnnamedBasin;
            basins.Add(new BasinChoice(
                recognizer.EntryId + ":" + DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer.UnnamedBasinId,
                recognizer.Title,
                DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer.UnnamedBasinId,
                recognizer.Title + " — " + unnamed.Label,
                string.Empty));
        }

        basins.Sort((left, right) => string.CompareOrdinal(left.Label, right.Label));
        return basins;
    }

    /// <summary>Every milestone a storylet can record, labelled with its recognizer and milestone label.</summary>
    public static IReadOnlyList<MilestoneChoice> Milestones(IReadOnlyList<RecognizerChoice> recognizers)
    {
        ArgumentNullException.ThrowIfNull(recognizers);
        var milestones = new List<MilestoneChoice>();
        foreach (var recognizer in recognizers)
        {
            foreach (var milestone in recognizer.Payload.Milestones)
            {
                milestones.Add(new MilestoneChoice(
                    recognizer.EntryId,
                    milestone.Id,
                    recognizer.Title + " — " + milestone.Label));
            }
        }

        milestones.Sort((left, right) => string.CompareOrdinal(left.Label, right.Label));
        return milestones;
    }

    /// <summary>The declared arguments of one fact type, in declaration order.</summary>
    public static IReadOnlyList<FactArgumentChoice> FactArguments(FactTypeChoice factType)
    {
        ArgumentNullException.ThrowIfNull(factType);
        var args = new List<FactArgumentChoice>(factType.Payload.Args.Count);
        foreach (var argument in factType.Payload.Args)
        {
            args.Add(new FactArgumentChoice(argument.Name, argument.Type, argument.Required));
        }

        return args;
    }

    /// <summary>
    /// The engine's tendency influence cap, or <c>null</c> when the engine entry is absent from the scope. The tendency
    /// editor reports the absence with a named diagnostic instead of substituting a cap.
    /// </summary>
    public static EngineTendencyCap? EngineCap(IReadOnlyList<DramaCatalogEntry> engineEntries)
    {
        ArgumentNullException.ThrowIfNull(engineEntries);
        foreach (var entry in engineEntries)
        {
            if (!string.Equals(entry.EntryId, EngineEntryId, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = Payload<EngineSettings>(entry);
            return new EngineTendencyCap(payload.TendencyInfluenceCap, entry.Version);
        }

        return null;
    }

    /// <summary>
    /// The tag terms for a storylet's tags: the storylets each tag touches, the tendency weights that bias it, and the
    /// agenda roles that carry it. Tags keep their payload order; unknown tags are still reported (with no terms).
    /// </summary>
    public static IReadOnlyList<StoryletTagTerm> TagTerms(
        IReadOnlyList<string> tags,
        IReadOnlyList<StoryletChoice> storylets,
        IReadOnlyList<TendencyChoice> tendencies,
        IReadOnlyList<AgendaRole> agendas)
    {
        ArgumentNullException.ThrowIfNull(tags);
        ArgumentNullException.ThrowIfNull(storylets);
        ArgumentNullException.ThrowIfNull(tendencies);
        ArgumentNullException.ThrowIfNull(agendas);

        var terms = new List<StoryletTagTerm>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in tags)
        {
            if (!seen.Add(tag))
            {
                continue;
            }

            var tagged = new List<TaggedStorylet>();
            foreach (var storylet in storylets)
            {
                if (Contains(storylet.Payload.Tags, tag))
                {
                    tagged.Add(new TaggedStorylet(storylet.EntryId, storylet.Title));
                }
            }

            var weighted = new List<TendencyWeightTerm>();
            foreach (var tendency in tendencies)
            {
                foreach (var weight in tendency.Payload.TagWeights)
                {
                    if (string.Equals(weight.Tag, tag, StringComparison.Ordinal))
                    {
                        weighted.Add(new TendencyWeightTerm(tendency.EntryId, tendency.Title, weight.Weight));
                    }
                }
            }

            var agendaRoles = new List<string>();
            foreach (var role in agendas)
            {
                if (Contains(role.AgendaTags, tag))
                {
                    agendaRoles.Add(role.Title);
                }
            }

            terms.Add(new StoryletTagTerm(tag, tagged, weighted, agendaRoles));
        }

        return terms;
    }

    private static bool Contains(IReadOnlyList<string> values, string value)
    {
        foreach (var candidate in values)
        {
            if (string.Equals(candidate, value, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<DramaCatalogEntry> LoadExistingAsync(
        IDramaCatalogStore store,
        string kind,
        string entryId,
        string scope,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(scope))
        {
            var current = await store.GetCurrentAsync(kind, entryId, cancellationToken);
            if (current is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{kind}', EntryId='{entryId}': the catalog entry does not exist.");
            }

            return current;
        }

        foreach (var candidate in await store.QueryAsync(kind, scope, null, cancellationToken))
        {
            if (string.Equals(candidate.EntryId, entryId, StringComparison.Ordinal))
            {
                return candidate;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='{kind}', EntryId='{entryId}', Scope='{scope}': the catalog entry does not exist in this scope.");
    }

    private static IReadOnlyList<DramaCatalogEntry> Order(IEnumerable<DramaCatalogEntry> entries)
    {
        var ordered = new List<DramaCatalogEntry>(entries);
        ordered.Sort((left, right) =>
        {
            var titleOrder = string.CompareOrdinal(left.Title, right.Title);
            return titleOrder != 0 ? titleOrder : string.CompareOrdinal(left.EntryId, right.EntryId);
        });
        return ordered;
    }

    private static T Payload<T>(DramaCatalogEntry entry)
        where T : class
    {
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        if (payload is T typed)
        {
            return typed;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{entry.Kind}', EntryId='{entry.EntryId}': the payload is not a {typeof(T).Name}.");
    }
}
