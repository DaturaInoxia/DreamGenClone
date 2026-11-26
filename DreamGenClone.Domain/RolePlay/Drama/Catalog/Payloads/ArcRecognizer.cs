namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>ArcRecognizer.roles</c>.</summary>
public sealed record ArcRole(string Name, string Eligibility);

/// <summary>B-170 DATA-MODEL 3.2 <c>ArcRecognizer.milestones</c>.</summary>
public sealed record Milestone(string Id, string Label, bool Repeatable, string FactPattern);

/// <summary>B-170 DATA-MODEL 3.2 <c>ArcRecognizer.episode</c> (re-entrant episodes).</summary>
public sealed record Episode(string Start, string End);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ArcRecognizer.basins</c>. <see cref="Ambient"/> (COMPLETION-TERMINAL, 2026-11-22) says the
/// basin is a resting state the span can show, not an ending: reaching it is never on its own a reason to schedule the
/// closing, and at the span end it supplies the closing storylet like any other reached basin. The default is false
/// (terminal), so a payload written before the flag existed keeps its old meaning.
/// </summary>
public sealed record Basin(
    string Id,
    string Label,
    string Ending,
    string Predicate,
    IReadOnlyList<string> ClosingTags,
    bool Ambient = false);

/// <summary>B-170 DATA-MODEL 3.2 <c>ArcRecognizer.unnamedBasin</c> (required, O-15).</summary>
public sealed record UnnamedBasin(string Label, IReadOnlyList<string> ClosingTags);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>ArcRecognizer</c>: milestones and ending basins. CEL fields are the source text.
/// </summary>
public sealed record ArcRecognizer(
    IReadOnlyList<ArcRole> Roles,
    IReadOnlyList<Milestone> Milestones,
    Episode? Episode,
    IReadOnlyList<Basin> Basins,
    UnnamedBasin UnnamedBasin);
