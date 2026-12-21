using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE FINISH FOLLOWS THE ACT (2026-11-29, operator: *"act.manual.him → finish in the next step"*). A finish's own
/// precondition names the <c>intimacy-step</c> codes it may end with — <c>finish.manual.him</c> accepts 3a/3c/4a/4d,
/// <c>finish.grinding</c> accepts 1c–1g/4c/2e, and the four <c>.her</c> variants their own lists. Those lists are what make a
/// finish "the matching finish" for the act in progress, and this type reads them from the pack rather than keeping a second
/// copy that could drift (the same rule that made <c>ActRungs.CodeOf</c> the one source for an act's code).
/// </summary>
public static class FinishCodes
{
    private static readonly Regex CodePattern = new(
        @"code:\s*'(?<code>[1-8][a-g])'",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// The codes a finish may end, in the order its precondition names them (empty when it names none — an unreachable
    /// finish, which the eligibility audit would show as a row with no feeding act).
    /// </summary>
    public static IReadOnlyList<string> Of(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var codes = new List<string>(8);
        foreach (Match match in CodePattern.Matches(storylet.Preconditions))
        {
            var code = match.Groups["code"].Value;
            if (!codes.Contains(code, StringComparer.Ordinal))
            {
                codes.Add(code);
            }
        }

        return codes;
    }

    /// <summary>True when the finish may end the act whose code is <paramref name="openCode"/>.</summary>
    public static bool Ends(Storylet storylet, string openCode)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentException.ThrowIfNullOrWhiteSpace(openCode);

        return Of(storylet).Contains(openCode, StringComparer.Ordinal);
    }
}
