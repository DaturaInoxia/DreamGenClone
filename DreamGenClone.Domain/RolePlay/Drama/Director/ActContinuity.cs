using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-142 spec v2 §9: THE ACT IN PROGRESS, as state. One pair, one code, the act's own words, the step it started at and
/// the scene it belongs to — written by the engine when an act lands, superseded by an appended <c>act-closed</c> when
/// the act ends (a finish landed, a deeper act replaced it, or the scene closed). Nothing is edited in place, so a replay
/// reads the same history.
/// <para>
/// <b>Why a record and not a contract input.</b> "The handjob is still happening" is physical state, not a narrative
/// thread and not a theme: themes decide whether a handjob is <i>in the room</i>, threads decide what the scene is
/// <i>about</i>, and neither says the handjob is still going on (the D-142 investigation's answer). The contract reads this
/// record through <see cref="Open"/>, which is why the record has to exist before the builder rule can key on it.
/// </para>
/// <para>
/// <b>I-17.</b> Both fact types this record uses are authored in the pack with provenance (<c>act-in-progress</c>,
/// <c>act-closed</c>), and their plain-language descriptions state the runtime effect: the act's one-act clause is
/// replaced by the continuity clause while it is open, and the record clears by a superseding fact.
/// </para>
/// </summary>
public sealed record OpenAct(string A, string B, string Code, string What, int StartedStep, int Scene);

/// <summary>
/// D-142: the reader and writer of the <c>act-in-progress</c> / <c>act-closed</c> pair. Pure: it reads committed facts and
/// the selected storylet, and returns engine effect strings the commit folds exactly like a storylet's own effects.
/// </summary>
public static class ActContinuity
{
    public const string InProgressFactType = "act-in-progress";

    public const string ClosedFactType = "act-closed";

    /// <summary>A finish landed: the act is over at its end.</summary>
    public const string FinishedHow = "finished";

    /// <summary>A different act replaced it: the close is written first, then the new open. The string value is the legacy
    /// journal marker; D-462's acts are a menu, so it does not claim the new act is deeper.</summary>
    public const string EscalatedHow = "escalated";

    /// <summary>The encounter ended under it (the boundary closed the scene).</summary>
    public const string SceneClosedHow = "scene-closed";

    /// <summary>
    /// They parted: the boundary closed the scene with the SEPARATION reason, so the act did not end at its own end — the
    /// two of them did. Spec §9 names it as its own value because the difference matters to a later beat: a finished act
    /// leaves the pair together, a separated one does not.
    /// </summary>
    public const string SeparatedHow = "separated";

    /// <summary>
    /// The newest act still open for a pair, or null when no act is open (or the newest one is closed). The pair is matched
    /// in either order, because a group act may name the same two people in its own order; the returned record keeps the
    /// fact's own order so the close names the pair the way the open did.
    /// </summary>
    public static OpenAct? Open(IReadOnlyList<Fact> facts, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(facts);

        OpenAct? open = null;
        foreach (var fact in facts)
        {
            if (!fact.Args.TryGetValue("a", out var first) || first is not string factA
                || !fact.Args.TryGetValue("b", out var second) || second is not string factB)
            {
                continue;
            }

            if (!IsPair(factA, factB, a, b))
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, ClosedFactType, StringComparison.Ordinal))
            {
                if (open is not null
                    && fact.Args.TryGetValue("code", out var closedCode)
                    && closedCode is string code
                    && string.Equals(code, open.Code, StringComparison.Ordinal))
                {
                    open = null;
                }

                continue;
            }

            if (!string.Equals(fact.FactTypeId, InProgressFactType, StringComparison.Ordinal))
            {
                continue;
            }

            open = new OpenAct(
                factA,
                factB,
                Arg(fact, "code"),
                Arg(fact, "what"),
                (int)Number(fact, "started"),
                (int)Number(fact, "scene"));
        }

                // D-358 (2026-12-13, session 16ca3505 step 10): an act can land with no act-in-progress fact of its own (the 6a
        // oral act did, after 2a closed), and then the whole encounter reads as closed: the display/frame exclusions, the
        // finish promotion and the act budget all key on the open act, so a frame took the next beat. The newest
        // intimacy-step in the scene is the act in progress when nothing opened it.
        //
        // EXCEPT: the fallback must never resurrect an act the scene has already closed. The first loop above returns
        // null as soon as the newest explicit act-closed supersedes the open. If we then scanned every historical
        // intimacy-step we would re-create the closed act on the very next beat (session 093d0854 steps 10-11, where the
        // contract still rendered "The encounter is still open" after scene-close). So the fallback runs only while the
        // pair's latest scene is open, and only for rung evidence stamped with that open scene.
        if (open is null && CurrentOpenScene(facts, a, b) is { } openScene)
        {
            Fact? newestStep = null;
            foreach (var fact in facts)
            {
                if (!string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                    || !fact.Truth
                    || !fact.Args.TryGetValue("a", out var first) || first is not string factA
                    || !fact.Args.TryGetValue("b", out var second) || second is not string factB
                    || !IsPair(factA, factB, a, b)
                    || !FactSceneIs(fact, openScene))
                {
                    continue;
                }

                if (newestStep is null || fact.StepIndex >= newestStep.StepIndex)
                {
                    newestStep = fact;
                }
            }

            if (newestStep is not null
                && newestStep.Args.TryGetValue("code", out var codeValue)
                && codeValue is string code
                && !string.IsNullOrWhiteSpace(code))
            {
                open = new OpenAct(a, b, code, "the act in progress", newestStep.StepIndex, openScene);
            }
        }
        return open;
    }

    /// <summary>
    /// The engine effects this beat commits for the pair, in order: the close of the act it replaces or ends, then — for an
    /// act — the new open. A beat that is not an act and ends nothing contributes nothing.
    /// <para>
    /// <b><paramref name="actLanded"/> is the rung, not the plan</b> (measured on night <c>75af4199</c>, 2026-11-29): an
    /// act's <c>intimacy-step</c> is withheld when its prose did not earn the rung (D-122 change 4, <c>CommitInput.Verified</c>),
    /// so a record written from the PLAN would claim an act is open that the state does not have — the next beat would be
    /// told to continue an act that never started, and no scene would ever open. When an act beat's rung was not earned,
    /// this method writes nothing at all: no open, and no close of the previous act either (nothing escalated).
    /// A FINISH is not gated this way, because the finish fact itself is not: it closes the open act whenever it is the
    /// beat.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> Effects(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<Fact> facts,
        int sceneNumber,
        int stepIndex,
        bool actLanded)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(facts);

        if (!TryPair(bindings, out var wife, out var other))
        {
            return [];
        }

        var code = ActRungs.CodeOf(storylet);
        var endsTheAct = storylet.Tags.Contains("finish", StringComparer.Ordinal) || WritesFinish(storylet);
        var open = Open(facts, wife, other);

        var effects = new List<string>(2);
        if (endsTheAct)
        {
            if (open is not null)
            {
                effects.Add(ClosedEffect(open.A, open.B, open.Code, FinishedHow, sceneNumber));
            }

            return effects;
        }

        if (code is null || !actLanded)
        {
            return effects;
        }

        if (open is not null && !string.Equals(open.Code, code, StringComparison.Ordinal))
        {
            effects.Add(ClosedEffect(open.A, open.B, open.Code, EscalatedHow, sceneNumber));
        }

        effects.Add(
            $"fact('{InProgressFactType}', {{a: '{Escape(wife)}', b: '{Escape(other)}', code: '{Escape(code)}', "
            + $"what: '{Escape(ActWhat(storylet))}', started: {stepIndex}, scene: {sceneNumber}}}, channel: 'Private')");
        return effects;
    }

    /// <summary>
    /// The closing effect for an act the boundary is ending because the SCENE closed under it (the separation, the
    /// satiety, the interruption). The boundary calls this once per scene it closes; the act's own pair is carried by the
    /// open record it reads.
    /// </summary>
    /// <summary>
    /// The closing effect for an act the boundary is ending, given the ending's <c>how</c>
    /// (<see cref="SceneClosedHow"/> or <see cref="SeparatedHow"/>). The boundary picks the value from its own close
    /// reason, so the mapping stays where the reason is decided.
    /// </summary>
    public static string SceneClosedEffect(OpenAct open, int sceneNumber, string how)
        => ClosedEffect(open.A, open.B, open.Code, how, sceneNumber);

    /// <summary>
    /// The act's own words for the record: its authored <c>betrayalWhat</c> ("her hand on his cock") when it has one,
    /// else the first must-include sentence — the same identity the contract's physical clause names. A ladder act with
    /// neither is a content defect, so it fails fast rather than recording an empty act.
    /// </summary>
    public static string ActWhat(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        if (!string.IsNullOrWhiteSpace(storylet.BetrayalWhat))
        {
            return storylet.BetrayalWhat.Trim();
        }

        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.Trim().TrimEnd('.').Trim();
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='Storylet': the act declares neither 'betrayalWhat' nor a must-include clause, so the act-in-progress "
            + "record has no words for what is happening. The record never invents one.");
    }

    private static string ClosedEffect(string a, string b, string code, string how, int sceneNumber)
        => $"fact('{ClosedFactType}', {{a: '{Escape(a)}', b: '{Escape(b)}', code: '{Escape(code)}', "
            + $"how: '{Escape(how)}', scene: {sceneNumber}}}, channel: 'Private')";

    /// <summary>True when the storylet's own effects write a <c>finish</c> fact (a finish inside an act).</summary>
    private static bool WritesFinish(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            if (CelParser.Parse(effect) is not CelCall call
                || call.Target is not CelIdentifier name
                || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
                || call.Arguments.Count == 0
                || call.Arguments[0].Value is not CelString factType)
            {
                continue;
            }

            if (string.Equals(factType.Value, "finish", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryPair(
        IReadOnlyDictionary<string, string> bindings,
        out string wife,
        out string other)
    {
        wife = string.Empty;
        other = string.Empty;
        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId) || string.IsNullOrWhiteSpace(wifeId))
        {
            return false;
        }

        var others = DramaRoles.OtherBindings(bindings);
        if (others.Count == 0)
        {
            return false;
        }

        wife = wifeId;
        other = others[0].Value;
        return true;
    }

    /// <summary>
    /// The pair's currently open scene number, or null when the pair's latest boundary is a close (or it has no scene
    /// yet). The explicit act fallback is only meaningful inside the scene that is open now; a historical scene's rung
    /// must not reopen an act after `scene-close`.
    /// </summary>
    private static int? CurrentOpenScene(IReadOnlyList<Fact> facts, string a, string b)
    {
        int? openScene = null;
        foreach (var fact in facts)
        {
            var isClosed = false;
            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                isClosed = false;
            }
            else if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
            {
                isClosed = true;
            }
            else
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var first) || first is not string factA
                || !fact.Args.TryGetValue("b", out var second) || second is not string factB
                || !IsPair(factA, factB, a, b))
            {
                continue;
            }

            if (isClosed)
            {
                openScene = null;
                continue;
            }

            if (fact.Args.TryGetValue("scene", out var value) && value is decimal scene)
            {
                openScene = (int)scene;
            }
        }

        return openScene;
    }

    private static bool FactSceneIs(Fact fact, int scene)
        => fact.Args.TryGetValue("scene", out var value) && value is decimal factScene && (int)factScene == scene;

    private static bool IsPair(string factA, string factB, string a, string b)
        => (string.Equals(factA, a, StringComparison.Ordinal) && string.Equals(factB, b, StringComparison.Ordinal))
            || (string.Equals(factA, b, StringComparison.Ordinal) && string.Equals(factB, a, StringComparison.Ordinal));

    private static string Arg(Fact fact, string name)
        => fact.Args.TryGetValue(name, out var value) && value is string text
            ? text
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Fact '{fact.FactId}' of type '{fact.FactTypeId}': argument '{name}' is required by the act record and is "
                + "missing. The record is never read with a default.");

    private static decimal Number(Fact fact, string name)
        => fact.Args.TryGetValue(name, out var value) && value is decimal number
            ? number
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Fact '{fact.FactId}' of type '{fact.FactTypeId}': numeric argument '{name}' is required by the act record "
                + "and is missing.");

    /// <summary>
    /// A value embedded in a CEL single-quoted string literal. The engine's CEL lexer does not implement escapes (a string
    /// ends at the next quote), so an apostrophe would silently truncate the effect and produce a malformed fact rather
    /// than an error. It is therefore refused by name: the act's own words are authored content and must not contain one.
    /// </summary>
    private static string Escape(string value)
    {
        if (value.IndexOf('\'') >= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The act record value \"{value}\" contains a single quote, which the CEL effect syntax cannot carry (the "
                + "lexer has no escapes). The record is written as an effect string, so the authored words must not "
                + "contain one.");
        }

        return value;
    }
}

