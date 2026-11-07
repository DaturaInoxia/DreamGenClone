namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>CompatibilityRule.effects</c>.</summary>
public sealed record CompatibilityEffect(string Dimension, string Amount);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>CompatibilityRule</c>: a B-193 section 6 rule over the <c>a</c> / <c>b</c> bindings.
/// CEL fields are the source text.
/// </summary>
public sealed record CompatibilityRule(string Applies, IReadOnlyList<CompatibilityEffect> Effects);
