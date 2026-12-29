using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the advisory classifier for a Prose-first verification profile. It decides whether a
/// verifier finding is a LITERARY-ONLY defect — a warning that commits with a journaled deviation and never triggers a
/// rewrite — or a state-changing defect that stays blocking.
/// <para>
/// The classifier considers the actual contract and the journaled state, not merely the verifier's label: a finding is
/// advisory only when the prose it quotes is demonstrably already-played material from the previous committed page
/// (whitespace-normalised containment), the finding is not a place/frame violation, and the profile's authored flags
/// cover its kind (a replay of an already-played action, or a harmless recap / repeated closing passage). If the
/// finding cannot be established as literary-only, it remains blocking with its uncertainty visible — conservative
/// acceptance, never a guessed classification.
/// An explicitly enabled narration extension also admits participant emotional color attributed to the supplied state;
/// narrator authority never becomes character knowledge or new fact evidence.
/// </para>
/// </summary>
public static class ProseFirstAdvisory
{
    /// <summary>
    /// The marker an advisory violation's evidence carries once the classifier has accepted it as literary-only. The
    /// marker is what the attempt record, the deviation event and the Director panel show, so a committed warning is
    /// visibly a warning and never reads as a blocking finding.
    /// </summary>
    public const string AdvisoryPrefix = "advisory(prose-first): ";

    /// <summary>
    /// Whether this violation is a literary-only finding under the request's Prose-first profile. Returns false for a
    /// Strict policy (no proseFirst block), for a place/frame violation, for a finding
    /// whose quoted prose is not already-played material from the previous page, and for a profile whose authored flag
    /// does not cover the finding's kind.
    /// </summary>
    public static bool IsAdvisory(RepairRequest request, VerificationViolation violation, string sceneText)
        => Classify(request, violation, sceneText) is not null;

    public static VerificationViolation? Classify(
        RepairRequest request, VerificationViolation violation, string sceneText)
    {
        var proseFirst = request.Policy.ProseFirst;
        if (proseFirst is null
            || violation.AgentId != RepairLoop.SceneAgentId
            || !VerificationKinds.TrySplit(violation.Evidence, out var kind, out var detail))
        {
            return null;
        }

        if (kind == VerificationKinds.ParticipantInteriority)
        {
            if (violation.Class is not (VerificationClass.Perception or VerificationClass.Leak)
                || proseFirst.Narration?.AllowParticipantInteriority is not true
                || request.Scene.Narration is null
                || violation.SubjectAgentId is not { Length: > 0 } subject
                || !ContractBuilder.ScenePositionsOf(request.Plan.Positions).Any(position => position.AgentId == subject)
                || !request.Scene.Narration.ParticipantStates.TryGetValue(subject, out var state)
                || violation.StateQuote is not { Length: > 0 } stateQuote
                || string.IsNullOrWhiteSpace(stateQuote)
                || !ContainsNormalized(state, stateQuote)
                || violation.RenderQuote is not { Length: > 0 } renderQuote
                || !IsUniqueRenderQuote(sceneText, renderQuote))
            {
                return null;
            }

            return Mark(violation);
        }

        if (violation.Class != VerificationClass.Continuity
            || kind != VerificationKinds.MustIncludeMissing)
        {
            return null;
        }

        // A place or frame violation is never literary: the page moved the beat, or the frame contradicted the room
        // graph. Both stay blocking whatever the profile says.
        if (string.Equals(kind, VerificationKinds.LocationDrift, StringComparison.Ordinal)
            || string.Equals(kind, VerificationKinds.FacadeInPlainSight, StringComparison.Ordinal)
            || detail.Contains("This beat happens in ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var previousPage = request.PreviousPageText;
        if (string.IsNullOrWhiteSpace(previousPage))
        {
            return null;
        }

        // A replay of an already-played action carries the contract's "Continue:" clause marker (the parser promotes
        // it to Continuity); a harmless recap or repeated closing passage quotes the previous page without it. The
        // profile's authored flags decide which of the two is advisory.
        var isReplay = detail.Contains(ContractBuilder.ContinueClausePrefix, StringComparison.OrdinalIgnoreCase);
        if (isReplay
            ? proseFirst.AdvisoryReplay is not true
            : proseFirst.AdvisoryRecap is not true)
        {
            return null;
        }

        var quotes = violation.RenderQuote is { Length: > 0 } supplied
            ? new[] { supplied }
            : ExtractQuotedProse(detail);
        var matches = quotes
            .Where(quote => ContainsNormalized(previousPage, quote) && IsUniqueRenderQuote(sceneText, quote))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return matches.Length == 1 ? Mark(violation with { RenderQuote = matches[0] }) : null;
    }

    /// <summary>
    /// Marks an advisory violation's evidence with the advisory marker, so every downstream reader (attempt record,
    /// deviation event, rejection message) shows it as the warning it is. Idempotent.
    /// </summary>
    public static VerificationViolation Mark(VerificationViolation violation)
        => violation.Evidence.StartsWith(AdvisoryPrefix, StringComparison.Ordinal)
            ? violation
            : violation with { Evidence = AdvisoryPrefix + violation.Evidence };

    /// <summary>
    /// Whether the evidence already carries the advisory marker (the decision path reads it back without re-running
    /// the classifier).
    /// </summary>
    public static bool IsMarked(VerificationViolation violation)
        => violation.Evidence.StartsWith(AdvisoryPrefix, StringComparison.Ordinal);

    /// <summary>
    /// The prose the verifier quoted as the replayed/repeated material, independent of its explanatory wording.
    /// Empty when the finding quotes no prose (a finding with no quoted prose cannot be established as
    /// literary-only, so it stays blocking).
    /// </summary>
    private static IReadOnlyList<string> ExtractQuotedProse(string detail)
    {
        var quotes = new List<string>();
        for (var offset = 0; offset < detail.Length;)
        {
            var open = detail.IndexOfAny(['"', '\u201c'], offset);
            if (open < 0)
                break;
            var close = detail.IndexOf(detail[open] == '"' ? '"' : '\u201d', open + 1);
            if (close < 0)
                break;
            var quote = detail[(open + 1)..close].Trim();
            if (quote.Length > 0)
                quotes.Add(quote);
            offset = close + 1;
        }
        return quotes;
    }

    private static bool IsUniqueRenderQuote(string scene, string quote)
    {
        if (string.IsNullOrWhiteSpace(quote))
            return false;
        var first = scene.IndexOf(quote, StringComparison.Ordinal);
        return first >= 0 && first == scene.LastIndexOf(quote, StringComparison.Ordinal);
    }

    /// <summary>
    /// Whitespace-normalised containment: the quoted material must appear in the previous page with every run of
    /// whitespace collapsed to one space, so a re-wrapped or re-flowed sentence still matches.
    /// </summary>
    private static bool ContainsNormalized(string haystack, string needle)
    {
        var normalizedHaystack = Normalize(haystack);
        var normalizedNeedle = Normalize(needle);
        return normalizedHaystack.Contains(normalizedNeedle, StringComparison.Ordinal);
    }

    private static string Normalize(string text)
        => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}