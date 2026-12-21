namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>TendencyBundle</c>: session biases over storylet tags.
/// </summary>
public sealed record TendencyBundle(
    IReadOnlyList<TagWeight> TagWeights,
    IReadOnlyList<string> Recognizers,
    string? ScenarioDistinction,
    /// <summary>
    /// D-087 (2026-11-27): A THEME THE PACK SWITCHES OFF. Retirement used to be per-entry and DB-local, so a fresh database
    /// re-seeded the pack and brought the theme straight back (D-065). This flag lives in the pack, which makes the decision
    /// durable: a disabled bundle contributes no theme weight and its spark family is never collected, so no night can ignite
    /// it - and re-enabling it is one word in the content file.
    /// </summary>
    bool Disabled = false);
