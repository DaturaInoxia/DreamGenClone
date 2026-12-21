using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>WritingStyle</c>: how the prose is written.
/// <para>
/// <b><c>DirectivesByRung</c> (added 2026-11-19, iteration 8).</b> A style's prose rules are written for the whole
/// session, and one of them can contradict a high rung: <c>style.sultry</c>'s "Favor atmosphere, tension, and sensory
/// detail over speed. Let desire accumulate before anything explicit happens." is correct at rung 1-3 and is the OPPOSITE
/// of what a rung-4 or rung-5 scene is for. The style therefore declares a directive set per rung band, and the prompt
/// builders use the set for the rung they are rendering at; a style that declares none (and every rung the map does not
/// name) uses <see cref="Directives"/>, so nothing changes below rung 4.
/// </para>
/// </summary>
public sealed record WritingStyle(
    IReadOnlyList<string> Directives,
    string Perspective,
    string Tense,
    IReadOnlyList<string> Avoid,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<int, IReadOnlyList<string>>? DirectivesByRung = null)
{
    /// <summary>The prose directives for the rung being rendered: the rung's set when the style declares one, else the style's own list.</summary>
    public IReadOnlyList<string> DirectivesFor(int rung)
        => DirectivesByRung is { Count: > 0 } byRung
            && byRung.TryGetValue(rung, out var directives)
            && directives.Count > 0
                ? directives
                : Directives;
}
