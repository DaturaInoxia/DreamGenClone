namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2: a numeric band. <c>min</c> and <c>max</c> are inclusive; a valid range has
/// <c>Min &lt;= Max</c>.
/// </summary>
public sealed record Range(decimal Min, decimal Max);

/// <summary>
/// B-170 DATA-MODEL 3.2: a stated fact seeded at genesis. The channel is always <c>Backstory</c> (the only
/// legal value; section 7 groups stated facts under <c>Channel = 'Backstory'</c>).
/// </summary>
public sealed record PropositionSeed(
    string FactTypeId,
    SortedDictionary<string, object> Args,
    bool Truth,
    string Channel);

/// <summary>B-170 DATA-MODEL 3.2: one weighted option inside <see cref="PresetOptions"/>.</summary>
public sealed record PresetOption(string PresetId, decimal Weight);

/// <summary>
/// B-170 DATA-MODEL 3.2: <c>PresetOptions = { options: { presetId, weight }[] }</c> with at least one option.
/// One option fixes the preset; several let genesis draw one per session.
/// </summary>
public sealed record PresetOptions(IReadOnlyList<PresetOption> Options);

/// <summary>B-170 DATA-MODEL 3.2 <c>TendencyBundle.tagWeights</c>: a tag and its salience multiplier.</summary>
public sealed record TagWeight(string Tag, decimal Weight);

/// <summary>B-170 DATA-MODEL 3.2: a dimension path bound to a numeric band (role ranges, preset ranges, narrow).</summary>
public sealed record DimensionRange(string Path, decimal Min, decimal Max);

/// <summary>B-170 DATA-MODEL 3.2: a role-scoped <see cref="Range"/> (couple satisfaction/love/commitment/resentment).</summary>
public sealed record RoleRange(string Role, Range Range);

/// <summary>B-170 DATA-MODEL 3.2: a count band (<c>{ min, max }</c>).</summary>
public sealed record CountRange(int Min, int Max);

/// <summary>B-170 DATA-MODEL 3.2: a weighted tag pool plus how many of them to draw (<c>desires</c> / <c>fantasies</c>).</summary>
public sealed record PoolAndCount(IReadOnlyList<TagWeight> Pool, CountRange Count);
