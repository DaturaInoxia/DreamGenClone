using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// One participant the prose matcher can recognise: an agent's display name and the sex the session's cast gives them.
/// Unknown-sex characters (a background extra whose role says nothing) are deliberately absent from the list: the
/// same-sex matcher must not guess a sex where the content has not declared one.
/// </summary>
public sealed record BoundaryAgent(string AgentId, string DisplayName, bool Male);

/// <summary>
/// One hit of a boundary rule's lexicon in prose. <see cref="Term"/> is the concrete term/phrase that matched;
/// <see cref="Detail"/> is the human-readable attribution evidence (" between two men (\"He kissed Dean\")") and is empty
/// for a pair-agnostic lexicon hit, so the caller's message reads exactly as it did before BOUNDARY-PROSE.
/// </summary>
public sealed record BoundaryProseHit(string Term, string Detail);

/// <summary>
/// ATTRIBUTION (2026-11-23): the matcher's two answers for one rule and one piece of prose.
/// <see cref="Confirmed"/> are the hits whose PAIR was resolved: two distinct participants are actually in contact and
/// they are the sex the rule scopes. <see cref="Ambiguous"/> are the term matches whose pair could not be resolved
/// (an ellipted subject, a pronoun with no antecedent, a body part whose owner is not in the sentence); they are NOT
/// violations — the caller raises a warning, never a hard failure, because a false positive at the close is worse than a
/// missed catch.
/// </summary>
public sealed record BoundaryProseMatch(
    IReadOnlyList<BoundaryProseHit> Confirmed,
    IReadOnlyList<BoundaryProseHit> Ambiguous)
{
    /// <summary>No hit and nothing ambiguous.</summary>
    public static readonly BoundaryProseMatch None = new([], []);

    /// <summary>The first confirmed hit, or null.</summary>
    public BoundaryProseHit? First => Confirmed.Count == 0 ? null : Confirmed[0];
}

/// <summary>
/// BOUNDARY-PROSE (2026-11-22), ATTRIBUTION (2026-11-23): the deterministic prose matcher for a hard boundary rule's
/// lexicon. It is the ONE matcher the deterministic verifier, the reader-close gate, and the extraction gate call, so a
/// rule's payload is the only place the forbidden words and their pair constraint live.
/// <para>
/// <b>Pair-agnostic rules</b> (no <see cref="BoundaryRule.Sex"/>): a term matches wherever it occurs, case-insensitively.
/// That is the pre-existing <c>BoundaryKind.Lexicon</c> behaviour and is unchanged.
/// </para>
/// <para>
/// <b>Pair-scoped rules</b> (<see cref="BoundaryRule.Sex"/> = <c>"same"</c>, the no-same-sex rule, or <c>"opposite"</c>):
/// a term only violates the rule when the two participants ACTUALLY IN CONTACT are of the scoped sexes. The measured
/// defect (seed 15, <c>ladder.1c</c>, the reader close) was a heterosexual sentence — his mouth at her throat, she drew
/// him back and kissed him — flagged as "a kiss between two men" because the matcher counted the nearest male cues on
/// each side of the word: both were the SAME man, and a third man elsewhere in the sentence would have done the same.
/// The attribution rule is therefore:
/// </para>
/// <list type="number">
/// <item><b>Clause first.</b> The sentence is split into clauses (<c>,</c> <c>;</c> <c> and </c>); only cues in the
/// contact's own clause can be its participants. A man mentioned in another clause is not in the contact.</item>
/// <item><b>The actor.</b> For a verb term (<c>kissed</c>) it is the nearest participant cue before the term in the
/// clause; with no cue there (a coordinated clause: "she drew him back and kissed him") it is the clause's inherited
/// subject — the subject of the previous clause — so the kiss is HERS, not the object's.</item>
/// <item><b>The body part's owner.</b> For a body-part term (<c>mouth on</c>, <c>lips met</c>) the actor is the possessor
/// of the part: <c>his mouth</c> is his, <c>Ken's mouth</c> is Ken's, <c>her lips</c> are hers. The part's owner is the
/// person doing the contacting; the noun phrase after the term is the person contacted.</item>
/// <item><b>Pronoun identity.</b> A pronoun resolves to the most recent agent of its gender named BEFORE it (carried
/// across sentences). Two cues with the same resolved agent are ONE participant, never a pair; "his … him" in one
/// sentence about one man is not two men.</item>
/// <item><b>Ambiguity is not a violation.</b> When the actor or the person contacted cannot be resolved (no cue, no
/// antecedent), the match is <see cref="BoundaryProseMatch.Ambiguous"/>: the caller warns and lets the prose stand. A
/// hard boundary needs a resolved pair, not a guess.</item>
/// </list>
/// <para>
/// <b>False-positive guard.</b> A bare body-part or male-pair mention is not contact: "Ken's mouth was dry when he looked
/// at Dean" contains two men and the word "mouth", and must NOT match. Only the rule's lexicon terms (contact
/// constructions such as <c>kissed</c>, <c>mouth on</c>, <c>lips met</c>) can be hits, and a hit additionally needs a
/// resolved pair in contact. This is also why the no-same-sex lexicon deliberately omits bare touch verbs
/// (<c>touched</c>, <c>hand on</c>): the rule's own description permits non-sexual, platonic contact between male
/// characters, so a hand on a shoulder is a permitted context and must not be flagged.
/// </para>
/// </summary>
public static class BoundaryProseMatcher
{
    /// <summary>The first lexicon hit in <paramref name="text"/>, or null. Pair-scoped rules need at least one agent.</summary>
    public static BoundaryProseHit? Match(string? text, BoundaryRuleEntry rule, IReadOnlyList<BoundaryAgent>? agents)
        => Inspect(text, rule, agents).First;

    /// <summary>
    /// Every lexicon match in <paramref name="text"/>, split into the ones whose pair was resolved
    /// (<see cref="BoundaryProseMatch.Confirmed"/>) and the ones whose pair could not be (the warning channel).
    /// </summary>
    public static BoundaryProseMatch Inspect(
        string? text,
        BoundaryRuleEntry rule,
        IReadOnlyList<BoundaryAgent>? agents)
    {
        ArgumentNullException.ThrowIfNull(rule);

        if (string.IsNullOrWhiteSpace(text) || rule.Payload.Lexicon is not { Count: > 0 } lexicon)
        {
            return BoundaryProseMatch.None;
        }

        var sex = rule.Payload.Sex;
        if (!string.Equals(sex, BoundaryRule.SameSex, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(sex, BoundaryRule.OppositeSex, StringComparison.OrdinalIgnoreCase))
        {
            var anywhere = MatchAnywhere(text, lexicon);
            if (anywhere is null)
            {
                return BoundaryProseMatch.None;
            }

            return new BoundaryProseMatch([anywhere], []);
        }

        IReadOnlyList<BoundaryAgent> participants;
        if (agents is null)
        {
            participants = [];
        }
        else
        {
            participants = agents;
        }

        return MatchPair(
            text,
            lexicon,
            participants,
            sameSex: string.Equals(sex, BoundaryRule.SameSex, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Whether a MODEL verifier's <c>Boundary</c> claim is confirmed by the deterministic rule (BOUNDARY-PROSE,
    /// 2026-11-22). The model verifier receives the boundary rule ids in each contract and can report a <c>boundaryHit</c>
    /// with no rule id; a measured rendered run then rejected a Ken/Becky (husband and wife) reader close with a
    /// self-contradicting "no same-sex content appears, so no boundary rule is violated" evidence, and the step died
    /// after three repairs. The deterministic lexicon is the rule's source of truth, so a model claim about a
    /// lexicon-bearing rule is accepted only when the matcher CONFIRMS the hit in the text the claim is about — an
    /// attributed pair, never an ambiguous one:
    /// <list type="bullet">
    /// <item>a claim naming a lexicon rule: confirmed only by a confirmed matcher hit for that rule;</item>
    /// <item>a claim naming a rule without a lexicon (a predicate/tag-only rule): the model is the only judge, keep it;</item>
    /// <item>a claim naming no rule: when a lexicon-bearing rule is in force, only a hit confirms it; when none is in
    /// force, the model is the only judge, keep it;</item>
    /// <item>a claim naming an unknown rule: never confirmed.</item>
    /// </list>
    /// </summary>
    public static bool ConfirmsModelClaim(
        string? claimedRuleId,
        string? text,
        IReadOnlyList<BoundaryRuleEntry> rules,
        IReadOnlyList<BoundaryAgent>? agents)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (claimedRuleId is not null)
        {
            foreach (var rule in rules)
            {
                if (!string.Equals(rule.Id, claimedRuleId, StringComparison.Ordinal))
                {
                    continue;
                }

                // A rule with no lexicon cannot be checked deterministically: the model is its only judge.
                if (rule.Payload.Lexicon is not { Count: > 0 })
                {
                    return true;
                }

                return Match(text, rule, agents) is not null;
            }

            // The claim names a rule that is not in force for this step: never confirm it.
            return false;
        }

        // No rule named: a deterministic boundary in force is the authority, so an unmatched claim is a hallucination.
        // With no lexicon-bearing rule in force, the model is the only judge and its claim is kept.
        var anyLexiconRule = false;
        foreach (var rule in rules)
        {
            if (rule.Payload.Lexicon is not { Count: > 0 })
            {
                continue;
            }

            anyLexiconRule = true;
            if (Match(text, rule, agents) is not null)
            {
                return true;
            }
        }

        return !anyLexiconRule;
    }

    private static BoundaryProseHit? MatchAnywhere(string text, IReadOnlyList<string> lexicon)
    {
        foreach (var term in lexicon)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                continue;
            }

            if (text.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return new BoundaryProseHit(term, string.Empty);
            }
        }

        return null;
    }

    private static BoundaryProseMatch MatchPair(
        string text,
        IReadOnlyList<string> lexicon,
        IReadOnlyList<BoundaryAgent> agents,
        bool sameSex)
    {
        var confirmedHits = new List<BoundaryProseHit>();
        var ambiguous = new List<BoundaryProseHit>();

        // The last agent of each sex named in the prose so far: a pronoun after the sentence break still refers to them.
        string? lastMale = null;
        string? lastFemale = null;

        foreach (var sentence in SplitSentences(text))
        {
            var context = Context.Build(sentence, agents, lastMale, lastFemale);
            if (context.Tokens.Count == 0)
            {
                continue;
            }

            lastMale = context.LastMale;
            lastFemale = context.LastFemale;

            foreach (var term in lexicon)
            {
                var termTokens = Tokenize(term);
                if (termTokens.Count == 0)
                {
                    continue;
                }

                for (var start = 0; start + termTokens.Count <= context.Tokens.Count; start++)
                {
                    if (!MatchesAt(context.Tokens, start, termTokens))
                    {
                        continue;
                    }

                    var clause = context.ClauseOf[start];
                    var clauseStart = context.ClauseStarts[clause];
                    var clauseEnd = context.ClauseEnds[clause];

                    // A term cannot span a clause boundary: the punctuation is the sentence's own segmentation.
                    if (start + termTokens.Count > clauseEnd)
                    {
                        continue;
                    }

                    var outcome = Attribute(context, start, termTokens, clause, clauseStart, clauseEnd, sameSex);
                    if (outcome is not { } confirmed)
                    {
                        // The pair could not be resolved: a warning for the caller, never a hard hit.
                        ambiguous.Add(new BoundaryProseHit(term, AmbiguousDetail(sentence)));
                        continue;
                    }

                    if (confirmed)
                    {
                        confirmedHits.Add(new BoundaryProseHit(term, PairDetail(sameSex, sentence)));
                    }
                }
            }
        }

        return new BoundaryProseMatch(confirmedHits, ambiguous);
    }

    /// <summary>
    /// The attribution for one term occurrence: is the pair IN CONTACT the rule's pair?
    /// <para>Returns <c>true</c> for a confirmed hit (two distinct, resolved participants of the rule's sexes),
    /// <c>false</c> for a resolved pair that is not the rule's pair (a heterosexual kiss under the no-same-sex rule),
    /// and <c>null</c> when the pair cannot be resolved at all — the ambiguity the caller warns about, never fails on.</para>
    /// </summary>
    private static bool? Attribute(
        Context context,
        int start,
        IReadOnlyList<string> termTokens,
        int clause,
        int clauseStart,
        int clauseEnd,
        bool sameSex)
    {
        var tokens = context.Tokens;

        // The actor: the nearest cue before the term is BOTH the subject of a verb and the possessor of a body part
        // ("Ken kissed", "his mouth on"), so one rule covers both term shapes.
        var actor = CueBefore(context, start - 1, clauseStart);
        if (actor is null)
        {
            // A coordinated clause with no cue of its own inherits the previous clause's subject: "she drew him back and
            // kissed him" — the kiss is the subject's, not the object's.
            actor = context.SubjectOfClause[clause];
        }

        var target = CueAfter(context, start + termTokens.Count, clauseEnd);

        if (actor is { } from && target is { } to)
        {
            if (SameParticipant(context, from, to))
            {
                // The same person named twice ("he kissed his own hand"): one participant, never a pair.
                return false;
            }

            // B13 (2026-11-26): the same-sex rule asked "are both men?", so a woman-woman contact matched nothing. It asks the
            // rule's real question now: the same sex, either sex.
            return sameSex ? from.Male == to.Male : from.Male != to.Male;
        }

        // A plural male pair immediately before the contact ("the two men kissed") has no object cue of its own; it is
        // still two men in contact, and only when no woman is in the clause.
        if (sameSex
            && actor is { Male: true }
            && PluralMalePairBefore(tokens, start)
            && !HasFemaleCue(context, clauseStart, clauseEnd))
        {
            return true;
        }

        // A term with a resolved side and an unresolved one is the measured class of false positive: warn, never fail.
        return null;
    }

    private static bool SameParticipant(Context context, Cue left, Cue right)
    {
        if (left.SameAsSubject || right.SameAsSubject)
        {
            return true;
        }

        if (left.AgentId is not null && right.AgentId is not null)
        {
            return string.Equals(left.AgentId, right.AgentId, StringComparison.Ordinal);
        }

        return left.Occurrence == right.Occurrence;
    }

    private static string PairDetail(bool sameSex, string sentence)
        => (sameSex ? " between two men" : " between a man and a woman") + " (\"" + Excerpt(sentence) + "\")";

    private static string AmbiguousDetail(string sentence)
        => " (attribution ambiguous, not judged: \"" + Excerpt(sentence) + "\")";

    private static string Excerpt(string sentence)
    {
        var collapsed = string.Join(' ', sentence.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= 120 ? collapsed : collapsed[..120] + "…";
    }

    private static bool MatchesAt(IReadOnlyList<string> tokens, int start, IReadOnlyList<string> termTokens)
    {
        for (var i = 0; i < termTokens.Count; i++)
        {
            if (!string.Equals(tokens[start + i], termTokens[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private readonly record struct Cue(bool Male, string? AgentId, int Occurrence, bool SameAsSubject);

    /// <summary>
    /// One sentence, tokenised with its clause map and the pronoun antecedents resolved left to right. It is the only
    /// thing the attribution needs, and building it once per sentence keeps the per-term search cheap.
    /// </summary>
    private sealed record Context(
        IReadOnlyList<string> Tokens,
        IReadOnlyList<int> ClauseOf,
        IReadOnlyList<int> ClauseStarts,
        IReadOnlyList<int> ClauseEnds,
        IReadOnlyList<Cue?> SubjectOfClause,
        IReadOnlyList<string?> MaleBefore,
        IReadOnlyList<string?> FemaleBefore,
        IReadOnlyList<BoundaryAgent> Agents,
        string? LastMale,
        string? LastFemale)
    {
        public static Context Build(
            string sentence,
            IReadOnlyList<BoundaryAgent> agents,
            string? lastMale,
            string? lastFemale)
        {
            var tokens = new List<string>();
            var clauseOf = new List<int>();
            var clauseStarts = new List<int>();
            var clauseEnds = new List<int>();

            foreach (var clause in SplitClauses(sentence))
            {
                var clauseTokens = Tokenize(clause);
                if (clauseTokens.Count == 0)
                {
                    continue;
                }

                clauseStarts.Add(tokens.Count);
                foreach (var token in clauseTokens)
                {
                    tokens.Add(token);
                    clauseOf.Add(clauseStarts.Count - 1);
                }

                clauseEnds.Add(tokens.Count);
            }

            if (tokens.Count == 0)
            {
                return new Context([], [], [], [], [], [], [], agents, lastMale, lastFemale);
            }

            var maleBefore = new List<string?>(tokens.Count);
            var femaleBefore = new List<string?>(tokens.Count);
            var male = lastMale;
            var female = lastFemale;
            for (var i = 0; i < tokens.Count; i++)
            {
                maleBefore.Add(male);
                femaleBefore.Add(female);
                if (AgentAt(tokens, i, agents, forward: true) is { } agent)
                {
                    if (agent.Male)
                    {
                        male = agent.AgentId;
                    }
                    else
                    {
                        female = agent.AgentId;
                    }
                }
            }

            var context = new Context(
                tokens,
                clauseOf,
                clauseStarts,
                clauseEnds,
                new Cue?[clauseStarts.Count],
                maleBefore,
                femaleBefore,
                agents,
                male,
                female);

            // The subject of each clause: its first participant cue, else the previous clause's subject (and for the
            // first clause, nothing — an ellipted opening clause has no antecedent inside this sentence).
            var subjects = new List<Cue?>(clauseStarts.Count);
            for (var clause = 0; clause < clauseStarts.Count; clause++)
            {
                Cue? subject = null;
                for (var i = clauseStarts[clause]; i < clauseEnds[clause]; i++)
                {
                    subject = CueAt(context, i);
                    if (subject is not null)
                    {
                        break;
                    }
                }

                if (subject is null && clause > 0)
                {
                    subject = subjects[clause - 1];
                }

                subjects.Add(subject);
            }

            return context with { SubjectOfClause = subjects };
        }
    }

    private static Cue? CueBefore(Context context, int from, int floor)
    {
        for (var i = from; i >= floor && i >= 0; i--)
        {
            var cue = CueAt(context, i);
            if (cue is not null)
            {
                return cue;
            }
        }

        return null;
    }

    private static Cue? CueAfter(Context context, int from, int ceiling)
    {
        for (var i = from; i < ceiling && i < context.Tokens.Count; i++)
        {
            var cue = CueAt(context, i);
            if (cue is not null)
            {
                return cue;
            }
        }

        return null;
    }

    /// <summary>
    /// The participant a token names, if any: an agent display name, a pronoun (resolved to the most recent agent of its
    /// gender), a possessive read through the noun it determines (<c>his wife</c> is the wife, <c>her husband</c> is the
    /// husband; <c>his own hand</c> is the subject's own body), or a gendered noun.
    /// </summary>
    private static Cue? CueAt(Context context, int index)
    {
        if (AgentAt(context.Tokens, index, context.Agents, forward: true) is { } agent)
        {
            return new Cue(agent.Male, agent.AgentId, index, false);
        }

        var token = context.Tokens[index];
        if (token is "his" or "her")
        {
            var next = index + 1 < context.Tokens.Count ? context.Tokens[index + 1] : null;
            if (next is "own")
            {
                return new Cue(token == "his", null, index, SameAsSubject: true);
            }

            if (next is not null && NounCue(next) is { } determined)
            {
                return resolvedPronoun(determined.Male, index);
            }

            return resolvedPronoun(token == "his", index);
        }

        if (token is "him" or "he")
        {
            return resolvedPronoun(true, index);
        }

        if (token is "she" or "hers")
        {
            return resolvedPronoun(false, index);
        }

        return NounCue(token) is { } noun ? new Cue(noun.Male, null, index, false) : null;

        Cue resolvedPronoun(bool male, int at)
        {
            var antecedent = male ? context.MaleBefore[at] : context.FemaleBefore[at];
            return new Cue(male, antecedent, at, false);
        }
    }

    private static BoundaryAgent? AgentAt(
        IReadOnlyList<string> tokens,
        int index,
        IReadOnlyList<BoundaryAgent> agents,
        bool forward)
    {
        foreach (var agent in agents)
        {
            if (string.IsNullOrWhiteSpace(agent.DisplayName))
            {
                continue;
            }

            var name = Tokenize(agent.DisplayName);
            if (name.Count == 0)
            {
                continue;
            }

            var start = forward ? index : index - name.Count + 1;
            if (start < 0 || start + name.Count > tokens.Count)
            {
                continue;
            }

            if (MatchesAt(tokens, start, name))
            {
                return agent;
            }
        }

        return null;
    }

    private static Cue? NounCue(string token)
    {
        if (token is "man" or "men" or "boy" or "boys" or "husband" or "guy" or "gentleman" or "male")
        {
            return new Cue(true, null, 0, false);
        }

        if (token is "woman" or "women" or "girl" or "girls" or "wife" or "lady" or "female")
        {
            return new Cue(false, null, 0, false);
        }

        return null;
    }

    private static bool PluralMalePairBefore(IReadOnlyList<string> tokens, int contactStart)
    {
        var floor = contactStart - 3;
        if (floor < 0)
        {
            floor = 0;
        }

        for (var i = contactStart - 1; i >= floor; i--)
        {
            if (tokens[i] != "men")
            {
                continue;
            }

            if (i >= 1 && tokens[i - 1] is "two" or "both" or "the")
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasFemaleCue(Context context, int clauseStart, int clauseEnd)
    {
        for (var i = clauseStart; i < clauseEnd; i++)
        {
            if (CueAt(context, i) is { Male: false })
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyList<string> SplitSentences(string text)
    {
        var sentences = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch is '.' or '!' or '?' or '\n' or '\r' or ';')
            {
                if (i > start)
                {
                    sentences.Add(text[start..i]);
                }

                start = i + 1;
            }
        }

        if (start < text.Length)
        {
            sentences.Add(text[start..]);
        }

        return sentences;
    }

    /// <summary>
    /// The clauses of one sentence: split on commas and on the coordinating <c>and</c>. Two clauses are the two halves of
    /// "she drew him back and kissed him", which is exactly where the measured false positive came from — the object of
    /// the first half must not become the actor of the second.
    /// </summary>
    private static IReadOnlyList<string> SplitClauses(string sentence)
    {
        var clauses = new List<string>();
        var start = 0;
        var i = 0;
        while (i < sentence.Length)
        {
            var ch = sentence[i];
            if (ch is ',' or ';')
            {
                if (i > start)
                {
                    clauses.Add(sentence[start..i]);
                }

                start = i + 1;
                i++;
                continue;
            }

            if ((ch == 'a' || ch == 'A')
                && i + 3 <= sentence.Length
                && string.Compare(sentence, i, "and", 0, 3, StringComparison.OrdinalIgnoreCase) == 0
                && (i == 0 || !char.IsLetterOrDigit(sentence[i - 1]))
                && (i + 3 == sentence.Length || !char.IsLetterOrDigit(sentence[i + 3])))
            {
                if (i > start)
                {
                    clauses.Add(sentence[start..i]);
                }

                start = i + 3;
                i += 3;
                continue;
            }

            i++;
        }

        if (start < sentence.Length)
        {
            clauses.Add(sentence[start..]);
        }

        return clauses;
    }

    private static IReadOnlyList<string> Tokenize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var tokens = new List<string>();
        var buffer = new System.Text.StringBuilder();
        foreach (var raw in text)
        {
            var ch = raw switch
            {
                '\u2019' => '\'',
                '\u2018' => '\'',
                _ => raw,
            };

            if (char.IsLetterOrDigit(ch))
            {
                buffer.Append(char.ToLowerInvariant(ch));
                continue;
            }

            if (ch == '\'' && buffer.Length > 0)
            {
                buffer.Append(ch);
                continue;
            }

            Flush(buffer, tokens);
        }

        Flush(buffer, tokens);
        return tokens;
    }

    private static void Flush(System.Text.StringBuilder buffer, List<string> tokens)
    {
        if (buffer.Length == 0)
        {
            return;
        }

        var token = buffer.ToString();
        buffer.Clear();

        // "Ken's" and "ken's" are the same participant as "Ken"; a trailing possessive is not part of the name.
        if (token.Length > 2 && token.EndsWith("'s", StringComparison.Ordinal))
        {
            token = token[..^2];
        }

        token = token.Trim('\'');
        if (token.Length > 0)
        {
            tokens.Add(token);
        }
    }
}
