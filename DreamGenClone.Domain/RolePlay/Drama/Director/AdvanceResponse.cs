using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-446 (operator ruling, 2026-12-18): the engine-side target response to an advance. The response is not a
/// two-outcome check and not prose: <see cref="AdvanceResponse.Resolve"/> reads the target's own state and returns
/// accept, refuse, compromise or defer, which the plan journals and the commit writes as an engine
/// <c>advance-answered</c> fact.
/// <para>
/// The willingness formula is the existing proposition/touch blend (libido, arousal and dyad attraction against
/// conscience, boundary firmness, guilt and the place's openness) plus the role terms the operator ruled:
/// the wife reads receptivity, marriage satisfaction and attention; the other man reads pursuit, trust and stakes.
/// The verdict bands are the operator's: accept &gt;= 0.55, compromise &gt;= 0.35, defer &gt;= 0.20, else refuse.
/// </para>
/// </summary>
public sealed record AdvanceResponseDecision(
    string StoryletId,
    string Kind,
    string InitiatorAgentId,
    string InitiatorRole,
    string TargetAgentId,
    string TargetRole,
    string Verdict,
    decimal Willingness,
    int? AppointmentMinute,
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    IReadOnlyList<string> Effects);

public static class AdvanceResponse
{
    /// <summary>The engine fact the response commits: <c>a</c> is the initiator, <c>b</c> the target.</summary>
    public const string FactType = "advance-answered";

    public const string Formal = "formal";
    public const string Display = "display";
    public const string Immediate = "immediate";
    public const string Act = "act";

    public const string Accept = "accept";
    public const string Refuse = "refuse";
    public const string Compromise = "compromise";
    public const string Defer = "defer";

    /// <summary>The operator-ruled verdict floors for an offer advance (band 1).</summary>
    public const decimal AcceptFloor = 0.55m;
    public const decimal CompromiseFloor = 0.35m;
    public const decimal DeferFloor = 0.20m;

    /// <summary>Each higher act band requires this much more willingness before it is accepted (act-level check).</summary>
    public const decimal BandStep = 0.15m;

    /// <summary>The tag the formal proposition beats carry so the resolver recognises them as offers.</summary>
    public const string FormalTag = "advance:formal";

    /// <summary>
    /// What kind of advance a storylet is, or null when it is not an advance. A display is the storylet whose own
    /// effects write <c>displayed</c> (the offer a viewer answers); a formal proposition carries <see cref="FormalTag"/>.
    /// </summary>
    public static string? KindOf(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        if (storylet.Tags.Contains(FormalTag, StringComparer.Ordinal))
        {
            return Formal;
        }

        if (storylet.Effects.Any(effect => effect.Contains("fact('displayed'", StringComparison.Ordinal)))
        {
            return Display;
        }

        // D-443/D-446/D-467: a ladder act is itself the offer; the target's state answers it. The actor's class and
        // the willingness floors come from the act's rung band, so a higher act needs the higher current willingness.
        if (storylet.Tags.Contains("ladder", StringComparer.Ordinal) && ActRungs.CodeOf(storylet) is not null)
        {
            return Act;
        }

        return storylet.Tags.Contains("advance:immediate", StringComparer.Ordinal) ? Immediate : null;
    }

    public static bool IsAdvance(Storylet storylet) => KindOf(storylet) is not null;

    /// <summary>The rung band of an act advance (1 for a non-act), so the verdict floors rise with the act.</summary>
    public static int BandOf(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        var code = ActRungs.CodeOf(storylet);
        return code is null ? 1 : ActRungs.BandOf(code) ?? 1;
    }

    /// <summary>
    /// Resolve the target's response to a selected advance beat. Null means the beat is not an advance, or it is not
    /// the wife/other pair (the plan's scope). The caller passes the storylet's bound roles and the read-only state;
    /// a missing dimension or place privacy is a configuration failure, never a default.
    /// </summary>
    public static AdvanceResponseDecision? Resolve(
        StoryletEntry entry,
        IReadOnlyDictionary<string, string> bindings,
        ICelState state)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(state);

        var kind = KindOf(entry.Payload);
        if (kind is null)
        {
            return null;
        }

        var initiatorRole = entry.Payload.Initiator?.Role;
        var targetRole = TargetRoleOf(initiatorRole);
        if (initiatorRole is null || targetRole is null)
        {
            return null;
        }

        if (!bindings.TryGetValue(initiatorRole, out var initiatorId) || string.IsNullOrWhiteSpace(initiatorId)
            || !bindings.TryGetValue(targetRole, out var targetId) || string.IsNullOrWhiteSpace(targetId)
            || !state.HasAgent(initiatorId) || !state.HasAgent(targetId))
        {
            return null;
        }

        var band = KindOf(entry.Payload) == Act ? BandOf(entry.Payload) : 1;
        var willingness = Willingness(state, targetId, initiatorId, targetRole, band);
        var verdict = VerdictForScore(willingness, band);
        var clauses = Clauses(kind, verdict, targetRole);
        var appointment = verdict == Defer ? state.ClockMinute + SecretMeeting.DeferralMinutes : (int?)null;
        var effects = EffectsOf(
            kind,
            verdict,
            entry.Id,
            initiatorId,
            initiatorRole,
            targetId,
            targetRole,
            willingness,
            appointment,
            entry.Payload);

        return new AdvanceResponseDecision(
            entry.Id,
            kind,
            initiatorId,
            initiatorRole,
            targetId,
            targetRole,
            verdict,
            willingness,
            appointment,
            clauses.MustInclude,
            clauses.MustNot,
            effects);
    }

    /// <summary>The target role for a wife/other advance, or null when the initiator is outside the pair.</summary>
    public static string? TargetRoleOf(string? initiatorRole)
        => initiatorRole switch
        {
            "wife" => "other",
            "other" => "wife",
            _ => null,
        };

    /// <summary>
    /// The willingness score of <paramref name="targetId"/> for an act/offer at <paramref name="band"/>. The base blend
    /// reproduces the proposition/touch checks' own weights; the role terms are the operator-ruled additions. A missing
    /// dyad reading is neutral (the relationship track is not seeded); a missing agent dimension or place privacy fails
    /// loudly.
    /// </summary>
    public static decimal Willingness(ICelState state, string targetId, string initiatorId, string targetRole, int band = 1)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (band < 1)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"Advance response: act band {band} is below band 1.");
        }

        var libido = state.AgentDimension(targetId, "sex.libido");
        var arousal = state.AgentDimension(targetId, "affect.arousal");
        var conscience = state.AgentDimension(targetId, "disposition.conscience");
        var boundary = state.AgentDimension(targetId, "disposition.boundaryFirmness");
        var guilt = state.AgentDimension(targetId, "affect.guilt");
        var attraction = TryDyad(state, targetId, initiatorId, "attraction");
        var privacy = state.LocationPrivacy(targetId);

        var positive = 0.45m * (libido / 100m) + 0.35m * (arousal / 100m) + 0.20m * (attraction / 100m);
        var negative = 0.40m * (conscience / 100m)
            + 0.25m * (boundary / 100m)
            + 0.20m * (1m - (privacy / 100m))
            + 0.15m * (guilt / 100m);
        var score = 0.5m + 1.15m * (positive - negative) + RoleTerm(state, targetId, initiatorId, targetRole);
        return Clamp(score, 0m, 1m);
    }

    /// <summary>
    /// The verdict band for a willingness score. Band 1 is the operator's band set; each higher act band shifts the
    /// three floors by <see cref="BandStep"/>, so a low score refuses/defers a higher act before it can be rendered and
    /// leaves the lower act as the counter.
    /// </summary>
    public static string VerdictForScore(decimal willingness, int band = 1)
    {
        if (band < 1)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"Advance response: act band {band} is below band 1.");
        }

        var shift = BandStep * (band - 1);
        if (willingness >= AcceptFloor + shift)
        {
            return Accept;
        }

        if (willingness >= CompromiseFloor + shift)
        {
            return Compromise;
        }

        if (willingness >= DeferFloor + shift)
        {
            return Defer;
        }

        return Refuse;
    }

    /// <summary>The latest verdict for the pair, or null when no advance has been answered yet.</summary>
    public static (string Verdict, int StepIndex)? LatestVerdict(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        (string Verdict, int StepIndex)? latest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                || !IsEngine(fact)
                || !IsPair(fact, wifeId, otherId)
                || !fact.Args.TryGetValue("verdict", out var value)
                || value is not string verdict)
            {
                continue;
            }

            if (latest is null || fact.StepIndex >= latest.Value.StepIndex)
            {
                latest = (verdict, fact.StepIndex);
            }
        }

        return latest;
    }

    /// <summary>
    /// A compromise is pending while the latest answered advance for the pair is a compromise and no act has landed
    /// since: the next act beat is the lower counter and the highest available band is withheld.
    /// </summary>
    public static bool HasPendingCompromise(IReadOnlyList<Fact> facts, string wifeId, string otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var latest = LatestVerdict(facts, wifeId, otherId);
        if (latest is null || !string.Equals(latest.Value.Verdict, Compromise, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && fact.StepIndex > latest.Value.StepIndex
                && IsPair(fact, wifeId, otherId))
            {
                return false;
            }
        }

        return true;
    }

    private static decimal RoleTerm(ICelState state, string targetId, string initiatorId, string targetRole)
    {
        if (string.Equals(targetRole, "wife", StringComparison.Ordinal))
        {
            var receptivity = state.AgentDimension(targetId, "disposition.receptivity");
            var attention = state.AgentDimension(targetId, "need.attention");
            var marriage = CoupleSatisfaction(state, targetId);
            var role = 0.15m * (receptivity / 100m) + 0.10m * (attention / 100m);
            if (marriage is not null)
            {
                role += 0.20m * (1m - (marriage.Value / 100m));
            }

            return role;
        }

        var pursuit = state.AgentDimension(targetId, "drive.pursuit");
        var attentionTerm = state.AgentDimension(targetId, "need.attention");
        var trust = TryDyad(state, targetId, initiatorId, "trust");
        var stakes = TryDyad(state, targetId, initiatorId, "stakes");
        return 0.20m * (pursuit / 100m)
            + 0.15m * (trust / 100m)
            + 0.10m * (stakes / 100m)
            + 0.05m * (attentionTerm / 100m);
    }

    private static decimal? CoupleSatisfaction(ICelState state, string agentId)
    {
        var spouse = state.SpouseOf(agentId);
        if (spouse is null)
        {
            return null;
        }

        try
        {
            var value = state.CoupleItem(agentId, spouse, "satisfaction", agentId);
            return value is decimal satisfaction ? satisfaction : null;
        }
        catch (DramaConfigurationException ex) when (ex.Code == "DRAMA-CEL-003")
        {
            // A fixture/cast with a spouse id but no seeded couple track has no marriage-satisfaction reading; the
            // other role terms still apply. A seeded session always carries the couple and reads it.
            return null;
        }
    }

    private static decimal TryDyad(ICelState state, string a, string b, string dimension)
        => state.TryDyadDimension(a, b, dimension, out var value) ? value : 0m;

    private static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) Clauses(
        string kind,
        string verdict,
        string targetRole)
    {
        var include = new List<string>(2);
        var mustNot = new List<string>(2);
        var display = string.Equals(kind, Display, StringComparison.Ordinal);
        var act = string.Equals(kind, Act, StringComparison.Ordinal);
        var subject = string.Equals(targetRole, "wife", StringComparison.Ordinal)
            ? "The wife"
            : string.Equals(targetRole, "other", StringComparison.Ordinal)
                ? "The other man"
                : "The target";
        var possessive = string.Equals(targetRole, "wife", StringComparison.Ordinal)
            ? "her"
            : string.Equals(targetRole, "other", StringComparison.Ordinal)
                ? "his"
                : "their";
        var pronoun = string.Equals(targetRole, "wife", StringComparison.Ordinal)
            ? "she"
            : string.Equals(targetRole, "other", StringComparison.Ordinal)
                ? "he"
                : "they";
        var offer = display ? "the display" : act ? "this act" : "the proposition";

        switch (verdict)
        {
            case Accept:
                if (display)
                {
                    // F1 (D-446): the display's own must-not forbids an out-loud acknowledgment. The accept clause names
                    // only visible attention/movement; it must not require a word.
                    include.Add(subject + " takes the display: " + possessive + " answer is visible in how "
                        + pronoun + (string.Equals(pronoun, "they", StringComparison.Ordinal) ? " look or move" : " looks or moves")
                        + " (a look, a step closer, a change in how they watch), and the display lands.");
                }
                else if (act)
                {
                    include.Add(subject + " takes the act: " + subject
                        + " is a willing participant and the act lands.");
                }
                else
                {
                    include.Add("The target answers YES to the proposition in this beat: the answer is clear and on the page. The encounter may follow on the next beat; no act happens in this beat.");
                }

                break;
            case Refuse:
                include.Add(subject + " refuses " + offer
                    + ": the no is a real answer (a look away, a turning away, or a silence that closes it). No act happens and no encounter opens from this beat.");
                mustNot.Add("an act or sexual contact in this beat");
                mustNot.Add("the encounter opening from this beat");
                break;
            case Compromise:
                include.Add(act
                    ? subject + " answers with a lesser act instead of this act: name plainly the act they would accept now. That counter-act may play next; this act does not happen in this beat."
                    : subject + " answers with a lesser act instead of the one offered: name plainly the act they would accept now. That counter-act may play next; the higher act does not happen in this beat.");
                mustNot.Add("the higher act happening in this beat");
                break;
            case Defer:
                include.Add(subject + " defers " + offer
                    + " - not now or not here; if they name a time or place, the appointment is made on the page. No act happens in this beat.");
                mustNot.Add("an act or sexual contact in this beat");
                break;
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Advance response: unknown verdict '{verdict}'.");
        }

        return (include, mustNot);
    }

    private static IReadOnlyList<string> EffectsOf(
        string kind,
        string verdict,
        string storyletId,
        string initiatorId,
        string initiatorRole,
        string targetId,
        string targetRole,
        decimal willingness,
        int? appointmentMinute,
        Storylet storylet)
    {
        var wifeId = string.Equals(initiatorRole, "wife", StringComparison.Ordinal) ? initiatorId : targetId;
        var otherId = string.Equals(initiatorRole, "other", StringComparison.Ordinal) ? initiatorId : targetId;
        var effects = new List<string>(6)
        {
            "fact('" + FactType + "', {a: '" + initiatorId + "', b: '" + targetId + "', kind: '" + kind
                + "', beat: '" + storyletId + "', verdict: '" + verdict + "', score: " + Number(willingness)
                + "}, channel: 'Private')",
        };

        switch (verdict)
        {
            case Accept:
                if (string.Equals(kind, Display, StringComparison.Ordinal))
                {
                    effects.Add("fact('display-answered', {a: '" + wifeId + "', b: '" + otherId
                        + "', what: '" + DisplayWhat(storylet, storyletId) + "', how: 'taken'}, channel: 'Private')");
                }
                else if (string.Equals(kind, Act, StringComparison.Ordinal))
                {
                    // The act's own effects carry the state change; the answer records that this actor's current
                    // willingness accepted this act. No separate proposition acceptance fact is invented.
                }
                else
                {
                    effects.Add("fact('desire-spoken', {a: '" + wifeId + "', b: '" + otherId
                        + "'}, channel: 'Private')");
                }

                if (!string.Equals(kind, Act, StringComparison.Ordinal))
                {
                    effects.Add("add(agent('" + targetId + "').affect.arousal, 6)");
                    effects.Add("add(agent('" + initiatorId + "').affect.tension, 4)");
                }

                break;
            case Refuse:
                // D-299 (kept): a refused explicit proposition is an ended approach, so its refusal carries the
                // approach marker the rebuffed phase reads; a display refusal keeps the display beat id.
                var refusalBeat = string.Equals(kind, Formal, StringComparison.Ordinal)
                    ? Rebuff.ApproachBeat
                    : storyletId;
                effects.Add("fact('advance-refused', {a: '" + initiatorId + "', b: '" + targetId
                    + "', beat: '" + refusalBeat + "'}, channel: 'Private')");
                if (string.Equals(kind, Display, StringComparison.Ordinal))
                {
                    effects.Add("fact('display-answered', {a: '" + wifeId + "', b: '" + otherId
                        + "', what: '" + DisplayWhat(storylet, storyletId) + "', how: 'refused'}, channel: 'Private')");
                }

                effects.Add("add(agent('" + initiatorId + "').affect.confidence, -6)");
                effects.Add("add(agent('" + targetId + "').affect.tension, 4)");
                break;
            case Compromise:
                effects.Add("add(agent('" + targetId + "').affect.arousal, 3)");
                effects.Add("add(agent('" + initiatorId + "').affect.tension, 3)");
                break;
            case Defer:
                effects.Add("fact('secret-meeting', {a: '" + wifeId + "', b: '" + otherId
                    + "', atMinute: " + (appointmentMinute ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "Advance response: a defer has no appointment minute.")) + "}, channel: 'Private')");
                effects.Add("add(agent('" + initiatorId + "').affect.tension, 2)");
                effects.Add("add(agent('" + targetId + "').affect.tension, 2)");
                break;
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Advance response: unknown verdict '{verdict}'.");
        }

        return effects;
    }

    /// <summary>The <c>what</c> a display storylet writes to its <c>displayed</c> fact, or the id when absent.</summary>
    private static string DisplayWhat(Storylet storylet, string storyletId)
    {
        foreach (var effect in storylet.Effects)
        {
            if (!effect.Contains("fact('displayed'", StringComparison.Ordinal))
            {
                continue;
            }

            var index = effect.IndexOf("what:", StringComparison.Ordinal);
            if (index < 0)
            {
                continue;
            }

            var rest = effect[(index + "what:".Length)..].TrimStart();
            if (rest.StartsWith('\''))
            {
                var end = rest.IndexOf('\'', 1);
                if (end > 1)
                {
                    return rest[1..end];
                }
            }
            else
            {
                var end = rest.IndexOfAny([',', '}']);
                if (end > 0)
                {
                    return rest[..end].Trim();
                }
            }
        }

        return storyletId;
    }

    private static bool IsPair(Fact fact, string wifeId, string otherId)
        => fact.Args.TryGetValue("a", out var a) && a is string left
            && fact.Args.TryGetValue("b", out var b) && b is string right
            && ((string.Equals(left, wifeId, StringComparison.Ordinal)
                 && string.Equals(right, otherId, StringComparison.Ordinal))
                || (string.Equals(left, otherId, StringComparison.Ordinal)
                    && string.Equals(right, wifeId, StringComparison.Ordinal)));

    private static bool IsEngine(Fact fact)
        => string.Equals(fact.Provenance, "Engine", StringComparison.Ordinal);

    private static decimal Clamp(decimal value, decimal min, decimal max)
        => value < min ? min : value > max ? max : value;

    private static string Number(decimal value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
