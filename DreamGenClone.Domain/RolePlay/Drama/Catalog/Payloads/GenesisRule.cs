namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>GenesisRule</c>: need/affect seeds, contradictions, and requirements.
/// <c>NeedSeed</c>/<c>AffectSeed</c> use <c>Target</c> + <c>Value</c>; <c>Contradiction</c>/<c>Requirement</c> use
/// <c>Predicate</c> + <c>Code</c> + <c>Message</c> + <c>Resolutions</c>. CEL fields are the source text.
/// </summary>
public sealed record GenesisRule(
    GenesisRuleKind RuleKind,
    string? Target,
    string? Value,
    string? Predicate,
    string? Code,
    string? Message,
    IReadOnlyList<string>? Resolutions);
