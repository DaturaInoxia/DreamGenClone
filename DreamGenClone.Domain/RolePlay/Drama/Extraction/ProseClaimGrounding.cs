namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: whether a prose-originated fact claim is grounded in the render it quotes.
/// <para>
/// An extraction reports a fact "the prose originated" together with an <c>evidenceSpan</c>. That span is checkable
/// without a model: if it does not appear in the render, the claim is about text that is not there. Catching that
/// first is free, and keeps a fabricated quote from ever reaching a verdict call or the reconciler.
/// </para>
/// The comparison folds case, collapses whitespace, and folds typographic quotes and dashes, because a model quoting
/// real prose will not reproduce the typography exactly.
/// </summary>
public static class ProseClaimGrounding
{
    public static bool IsGrounded(string renderText, string evidenceSpan)
    {
        ArgumentNullException.ThrowIfNull(renderText);
        ArgumentNullException.ThrowIfNull(evidenceSpan);

        if (evidenceSpan.Trim().Length == 0)
        {
            return false;
        }

        return Normalize(renderText).Contains(Normalize(evidenceSpan), StringComparison.Ordinal);
    }

    private static string Normalize(string value)
    {
        var builder = new System.Text.StringBuilder(value.Length);
        var pendingSpace = false;
        foreach (var character in value)
        {
            var folded = character switch
            {
                '\u2018' or '\u2019' => '\'',
                '\u201c' or '\u201d' => '"',
                '\u2013' or '\u2014' => '-',
                '\u2026' => '.',
                _ => character,
            };

            if (char.IsWhiteSpace(folded))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(char.ToLowerInvariant(folded));
        }

        return builder.ToString();
    }
}
