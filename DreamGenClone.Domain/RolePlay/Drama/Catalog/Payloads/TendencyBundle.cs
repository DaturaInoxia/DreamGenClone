namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>TendencyBundle</c>: session biases over storylet tags.
/// </summary>
public sealed record TendencyBundle(
    IReadOnlyList<TagWeight> TagWeights,
    IReadOnlyList<string> Recognizers,
    string? ScenarioDistinction);
