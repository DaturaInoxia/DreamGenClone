using DreamGenClone.Domain.ModelManager;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Places the trigger tokens a scene LoRA's catalogue row requires at the START of the compiled prompt — the position
/// the fal realism adapter documents ("the LoRA REQUIRES the trigger token at the start of the prompt; without it the
/// LoRA contributes nothing").
///
/// <para>
/// Applied by the RENDER HANDLER rather than by the composer: a composition staged today and started after a restart,
/// a record rendered from a stored <c>PromptSnapshot</c>, and a manually edited prompt all reach the graph through the
/// same path, so the token cannot be lost by any of them. A token the prompt already opens with is left alone, so a
/// re-render or an operator's own placement is never doubled.
/// </para>
/// </summary>
public static class SceneVideoPromptTriggers
{
    /// <summary>
    /// Returns <paramref name="prompt"/> with every distinct trigger token from <paramref name="loras"/> prepended in
    /// stack order. A stack with no tokens returns the prompt unchanged (byte-identical, so a LoRA-free render and a
    /// trigger-free stack keep producing exactly the document the compiler emitted).
    /// </summary>
    public static string Apply(string prompt, IReadOnlyList<ResolvedSceneLora> loras)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(loras);

        var tokens = new List<string>();
        foreach (var lora in loras)
        {
            var token = lora.TriggerToken?.Trim();
            if (string.IsNullOrEmpty(token)
                || tokens.Contains(token, StringComparer.OrdinalIgnoreCase)
                || OpensWithToken(prompt, token))
            {
                continue;
            }

            tokens.Add(token);
        }

        return tokens.Count == 0
            ? prompt
            : string.Join(' ', tokens) + " " + prompt;
    }

    private static bool OpensWithToken(string prompt, string token)
    {
        var trimmed = prompt.TrimStart();
        if (!trimmed.StartsWith(token, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (trimmed.Length == token.Length)
        {
            return true;
        }

        var next = trimmed[token.Length];
        return char.IsWhiteSpace(next) || char.IsPunctuation(next);
    }
}
