using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// LLM-driven scene-image prompt builder (Seedream/OpenAI-protocol era). Composes system + user
/// messages for a text pre-processor model that drafts the image prompt from an interaction + scene
/// context + settings, then parses the model's output. Distinct from
/// <see cref="IPonySceneImagePromptBuilder"/>, which projects beats deterministically for Pony/ComfyUI.
/// </summary>
public interface ISceneImageLLMPromptBuilder
{
    (string SystemPrompt, string UserPrompt) BuildMessages(
        CompiledMediaBrief brief,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? refineInstruction);

    /// <summary>
    /// Canonical composition-path variant that also receives the scenario characters so the builder
    /// can inject each depicted character's fixed physical appearance, plus optional per-character
    /// appearance overrides/removals (key = character id or name; empty string = drop that character's
    /// appearance line). The default implementation delegates to the character-less overload
    /// (Pony/API builders ignore characters); the SDXL builder overrides this to append the
    /// authoritative appearance block.
    ///
    /// <paramref name="canonicalAppearance"/> is each character's AUTHORED appearance text (B-132), keyed the same way
    /// as an override, or null when the caller resolved none. It OUTRANKS the attribute-derived block, because it is
    /// the text the operator edits and every other consumer already reads it. The CALLER resolves it: the identity
    /// services are async and these builders are deliberately not, so the texts arrive here as data.
    ///
    /// <paramref name="povProjection"/> is the frame for this POV, resolved by the caller from the COMPILED brief. The
    /// caller owns that resolution because only it holds the compiled brief: the brief passed to this method may already
    /// have had elements removed by overrides/bindings (a bound location removes <c>frozenState.location</c>, a pose
    /// removes <c>position</c>), and a frame must not be projected from a prompt payload stripped of the geometry it
    /// needs. Null means "resolve it here from the brief I was given" — the behaviour for a direct caller such as a test.
    /// </summary>
    (string SystemPrompt, string UserPrompt) BuildMessages(
        CompiledMediaBrief brief,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? refineInstruction,
        IReadOnlyList<Character>? characters,
        IReadOnlyDictionary<string, string>? appearanceOverrides = null,
        IReadOnlyDictionary<string, string>? canonicalAppearance = null,
        ScenePromptOverrides? effectiveOverrides = null,
        IReadOnlyList<ReferenceApplicationSelection>? referenceBindings = null,
        SceneImagePovProjection.Projection? povProjection = null,
        IReadOnlyDictionary<string, string>? appearanceElementOverrides = null)
        => BuildMessages(brief, pov, settings, resolvedPolicy, refineInstruction);

    /// <summary>Compose the system + user messages for the pre-processor model.</summary>
    (string SystemPrompt, string UserPrompt) BuildMessages(
        RolePlaySession session,
        RolePlayInteraction interaction,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null);

    /// <summary>
    /// Compose the system + user messages from a full-turn context (CR-006 P2). The turn's
    /// interactions (including the Narrative omniscient synthesis) contribute setting detail.
    /// </summary>
    (string SystemPrompt, string UserPrompt) BuildMessages(
        RolePlaySession session,
        FullTurnContext fullTurn,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null,
        SceneImageBeat? selectedBeat = null,
        string? pov = null);

    /// <summary>
    /// B-170 T-S2-42 / DATA-MODEL 9.3: the same full-turn composition with the explicitness phase supplied by
    /// <see cref="ISceneImageNarrativeContext"/> instead of read from <c>AdaptiveScenarioState.CurrentPhase</c>. The
    /// legacy overload above delegates here with that phase, so its output is byte-identical.
    /// </summary>
    (string SystemPrompt, string UserPrompt) BuildMessages(
        RolePlaySession session,
        FullTurnContext fullTurn,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        NarrativePhase explicitnessPhase,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null,
        SceneImageBeat? selectedBeat = null,
        string? pov = null);

    /// <summary>
    /// Compose the system + user messages from the OPERATOR'S OWN instruction instead of a scene source
    /// (<see cref="SceneImagePromptSource.UserIntent"/>). The default implementation FAILS FAST: a builder that has not
    /// adopted this source must say so by name rather than silently drafting from the scene and pretending it honoured
    /// the intent.
    /// </summary>
    (string SystemPrompt, string UserPrompt) BuildIntentMessages(
        string userIntent,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        IReadOnlyList<ReferenceApplicationSelection>? referenceBindings = null)
        => throw new NotSupportedException(
            $"Prompt builder '{GetType().Name}' does not support the 'User Intent' prompt source.");

    /// <summary>Parse the pre-processor output into the editable prompt (+ pulled excerpt).
    /// Tolerates a JSON envelope {{prompt, excerpt}} or plain text. Fails fast on empty/overlong.</summary>
    SceneImagePreprocessorResult ParseOutput(string rawOutput);
}