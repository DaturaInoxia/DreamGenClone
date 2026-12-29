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
/// (either the whole passage is whitespace-normalised contained, or it is a near-verbatim reuse — a long exact shared
/// word run with most of its words drawn from that page, see <see cref="IsAlreadyPlayed"/>), the finding is not a
/// place/frame violation, and the profile's authored flags cover its kind (a replay of an already-played action, or a
/// harmless recap / repeated closing passage). If the finding cannot be established as literary-only, it remains
/// blocking with its uncertainty visible — conservative acceptance, never a guessed classification.
/// An explicitly enabled narration extension also admits a listed present participant's own interiority and residue
/// (D-603); narrator authority never becomes character knowledge or new fact evidence. A scene Leak finding the model
/// still reports against that permitted material is a safety-net advisory only when it names the listed participant,
/// so an outsider's interiority stays blocking.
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

        if (kind == VerificationKinds.PrivateInPublic || kind == VerificationKinds.CovertInPublic)
        {
            // D-603: under narration authority, a listed present participant's OWN interiority, residue and consequence
            // are permitted narration, so the verifier should not report them at all (VerifierPromptTemplate). If the
            // model still over-reports a scene privateInPublic/covertInPublic line, this safety net commits it as a
            // journaled advisory instead of spending the repair round or rejecting the beat. The attributed subject
            // must be one of the scene's narration participants: an outsider's interiority, an unattributed Leak, a
            // Strict profile, or a scene without narration authority stays blocking.
            if (violation.Class != VerificationClass.Leak
                || proseFirst.Narration?.AllowParticipantInteriority is not true
                || request.Scene.Narration is null
                || violation.SubjectAgentId is not { Length: > 0 } subject
                || !ContractBuilder.ScenePositionsOf(request.Plan.Positions).Any(position => position.AgentId == subject)
                || !request.Scene.Narration.ParticipantStates.ContainsKey(subject)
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
            .Where(quote => IsAlreadyPlayed(previousPage, quote) && IsUniqueRenderQuote(sceneText, quote))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return matches.Length == 1 ? Mark(violation with { RenderQuote = matches[0] }) : null;
    }

    private const int ReplayedRunMinimumWords = 8;

    private const decimal ReplayedQuoteMinimumCoverage = 0.75m;

    /// <summary>
    /// Session `9aed5daa` step 27 (2026-12-29): the writer replayed the previous page's closing action with light
    /// edits ("his hand racing faster" became "his fingers racing faster"; "against her pussy" became "against Becky's
    /// soaked pussy"). The strict containment check missed that near-verbatim replay, so the Prose-first profile's
    /// replay warning stayed blocking and spent the repair round on re-renders that reproduced the same paragraph.
    /// The evidence is still deterministic: a quoted passage is already-played when the whole quote occurs in the
    /// previous page, or when it is long enough, most of its words appear in that page (multiset coverage), and it
    /// shares a contiguous verbatim word run with it. The shared run is exact text — no similarity score and no
    /// inferred rewrite. Place/frame guards and the unique-current-quote check still run before this.
    /// </summary>
    private static bool IsAlreadyPlayed(string previousPage, string quote)
    {
        if (ContainsNormalized(previousPage, quote))
        {
            return true;
        }

        var quoteTokens = Tokens(quote);
        if (quoteTokens.Count < ReplayedRunMinimumWords)
        {
            return false;
        }

        var pageTokens = Tokens(previousPage);
        var pageCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in pageTokens)
        {
            pageCounts[token] = pageCounts.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        var covered = 0;
        foreach (var token in quoteTokens)
        {
            if (pageCounts.TryGetValue(token, out var count) && count > 0)
            {
                pageCounts[token] = count - 1;
                covered++;
            }
        }

        if (covered / (decimal)quoteTokens.Count < ReplayedQuoteMinimumCoverage)
        {
            return false;
        }

        return LongestCommonRun(quoteTokens, pageTokens) >= ReplayedRunMinimumWords;
    }

    private static IReadOnlyList<string> Tokens(string text)
    {
        var tokens = new List<string>();
        var current = new System.Text.StringBuilder();
        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Append(char.ToLowerInvariant(character));
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    private static int LongestCommonRun(IReadOnlyList<string> first, IReadOnlyList<string> second)
    {
        var previous = new int[second.Count + 1];
        var longest = 0;
        for (var i = 1; i <= first.Count; i++)
        {
            var current = new int[second.Count + 1];
            for (var j = 1; j <= second.Count; j++)
            {
                if (string.Equals(first[i - 1], second[j - 1], StringComparison.Ordinal))
                {
                    current[j] = previous[j - 1] + 1;
                    if (current[j] > longest)
                    {
                        longest = current[j];
                    }
                }
            }

            previous = current;
        }

        return longest;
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