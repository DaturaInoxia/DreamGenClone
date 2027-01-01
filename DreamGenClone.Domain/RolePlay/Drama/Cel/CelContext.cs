using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>B-170 DATA-MODEL section 5.3: the context a CEL expression is evaluated in (determines bindings and path rights).</summary>
public enum CelContextKind
{
    Storylet,
    ArcRecognizer,
    Reason,
    DriftRule,
    CompatibilityRule,
    GenesisRule,
    FactTypeEffects,
}

/// <summary>Evaluation context: the kind plus the binding names (role names) in scope.</summary>
public sealed record CelContext(CelContextKind Kind, IReadOnlySet<string> Bindings)
{
    /// <summary>D-621g: optional binding types for typed CEL contexts (reason progress fact args).</summary>
    public IReadOnlyDictionary<string, CelType>? BindingTypes { get; init; }
}
