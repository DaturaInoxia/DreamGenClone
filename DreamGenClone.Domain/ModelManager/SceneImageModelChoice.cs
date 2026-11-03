namespace DreamGenClone.Domain.ModelManager;

/// <summary>
/// Lightweight, UI-facing choice describing one enabled image model for the Studio model selector.
/// Carries the model's scene-image family + prompt dialect so the UI can show the matching
/// prompt tab (Pony tags vs natural language) for the model the user has selected.
/// </summary>
public sealed record SceneImageModelChoice(
    string ModelId,
    string DisplayName,
    string ModelIdentifier,
    string ProviderName,
    bool HasIdentity)
{
    /// <summary>
    /// The provider this model belongs to, so a picker can GROUP by provider (one <c>optgroup</c> per provider)
    /// instead of rendering one flat interleaved list the operator has to read provider-by-provider themselves.
    /// </summary>
    public string ProviderId { get; init; } = string.Empty;

    /// <summary>
    /// This row is THE configured default model. The pickers list it first and preselect it.
    /// </summary>
    public bool IsDefaultModel { get; init; }

    /// <summary>
    /// This row's provider is THE configured default provider. The pickers list its group first, so the
    /// default model the operator chose is at the top of the list rather than buried among the providers.
    /// </summary>
    public bool IsDefaultProvider { get; init; }

    public SceneImageModelFamily Family { get; init; } = SceneImageModelFamily.Unknown;

    public SceneImagePromptDialect Dialect { get; init; } = SceneImagePromptDialect.Unknown;

    /// <summary>
    /// True when this editor model's configured editor LoRA carries the
    /// <see cref="ImageEditorLoraCapability.MultiAngleCamera"/> capability. The Camera tab lists only such
    /// models, so a camera prompt can never be sent to a model whose LoRA cannot execute it.
    /// </summary>
    public bool SupportsMultiAngleCamera { get; init; }

    /// <summary>
    /// The trigger token of this model's multi-angle LoRA (<c>&lt;sks&gt;</c> for the 2511 adapter, <c>&lt;qma&gt;</c>
    /// for the 2.1 QMA adapter). Null for models that are not camera models; the Camera tab derives the instruction
    /// from the selected model's own token instead of hardcoding one adapter's grammar.
    /// </summary>
    public string? CameraTrigger { get; init; }

    /// <summary>
    /// The visual strategies this model can actually execute (<c>TextOnly</c> plus each declared and qualified
    /// graph strategy), so a reference panel offers the selected model's real capabilities instead of a list frozen
    /// per page. A model whose identity travels as its own reference images therefore offers
    /// <c>NativeMultiReference</c>, which a hardcoded text-only list had hidden (reported 2026-09-24: "the identity
    /// is not available to allow but it should be" with Qwen-Image-2.1 selected).
    /// </summary>
    public IReadOnlyList<string> QualifiedStrategies { get; init; } = [];

    /// <summary>
    /// The model's OWN configured ACCEPTANCE limit on reference image count, read from the same capability
    /// qualification the render reads (the <c>NativeMultiReference</c> entry). A host does not invent this number:
    /// the composer plans bindings from it, and the planner's measured pose ceiling is applied ON TOP of it rather
    /// than instead of it. <c>0</c> means this model declares no reference capacity at all - which is the honest
    /// answer for a model that carries identity some other way - and a step that offers reference slots on such a
    /// model must fail naming the missing configuration rather than guess a limit.
    /// </summary>
    public int MaxReferences { get; init; }
}
