using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B7 (2026-11-28, session 4b579265): the prologue must describe THIS couple's sexual situation, not a template. The audit's
/// opening was arrival only - bags, coats, "we should go in before they start talking about us", and a keyword scan found
/// `sex 0, bed 0, tired 0, years 0, desire 0`. The cast was a voyeur husband and an uninhibited high-libido wife with a marriage
/// that had trust and some resentment, and none of it reached the page; an earlier cast with the opposite readings produced the
/// same opening. <b>A template was being satisfied, not a marriage described.</b>
/// <para>
/// This reads the state the genesis seed already decided - libido, attentiveness, compersion, the marriage dyad's trust and
/// resentment - and emits ONE concrete relational thing the opening scene must show. It is a must-include, so it is enforced by
/// the verifier rather than hoped for by the prompt.
/// </para>
/// </summary>
public static class OpeningSituation
{
    /// <summary>The clause the opening scene must show, or null when the state says nothing specific (a fixture, a cast with no
    /// marriage). It never returns a generic sentence: a generic opening is the defect this exists to remove.</summary>
    public static string? Clause(DramaState state, IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);

        var wife = Agent(state, bindings, DramaRoles.Wife);
        var husband = Agent(state, bindings, DramaRoles.Husband);
        if (wife is null || husband is null)
        {
            return null;
        }

        var wifeLibido = Dimension(wife, "sex.libido");
        var husbandLibido = Dimension(husband, "sex.libido");
        var attentiveness = Dimension(husband, "disposition.attentiveness");
        var compersion = Dimension(husband, "disposition.compersion");
        var trust = Dyad(state, husband.AgentId, wife.AgentId, "trust");
        var resentment = Dyad(state, husband.AgentId, wife.AgentId, "resentment");

        // The order is the brief's own list, most specific first. The first reading the state supports is the one the opening
        // must show: one concrete thing, not a paragraph of personality.
        if (compersion >= 55m || attentiveness >= 70m)
        {
            return "IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned: the opening shows him watching her - "
                + "getting ready, or noticed by other men - and her knowing he likes it, and NEITHER of them saying so. The "
                + "looking is the thing that cannot be mentioned, and it is the first thing on the page.";
        }

        if (wifeLibido >= 65m && husbandLibido <= 45m)
        {
            return "IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned: one of them SAYS a line that states "
                + "the gap out loud - she is hungrier than he asks for, or he is quieter than she needs - and it lands as almost "
                + "a joke. It is spoken, not thought, and it is the first thing the reader hears.";
        }

        if (wifeLibido >= 65m && husbandLibido >= 65m)
        {
            return "IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned: one of them SAYS a concrete line "
                + "about their appetite - what they do, want, or have not done in years - so the night has somewhere to start from.";
        }

        if (resentment >= 16m)
        {
            return "IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned: a small resentment surfaces as a joke "
                + "that is not funny, and the other one lets it pass without answering it.";
        }

        if (trust >= 30m)
        {
            return "IN THE FIRST TWO SENTENCES, before the bags or the party are mentioned: one of them says the line that only "
                + "trust allows - the thing they are allowed to say to each other and to nobody else.";
        }

        return null;
    }

    private static AgentRuntime? Agent(DramaState state, IReadOnlyDictionary<string, string> bindings, string role)
    {
        if (!bindings.TryGetValue(role, out var agentId) || string.IsNullOrWhiteSpace(agentId))
        {
            return null;
        }

        return state.Agents.TryGetValue(agentId, out var runtime) ? runtime : null;
    }

    private static decimal Dimension(AgentRuntime agent, string dimension)
        => RequiredDimension.Read(agent.Dims, dimension, $"agent '{agent.AgentId}'");

    private static decimal Dyad(DramaState state, string a, string b, string dimension)
    {
        var key = StateCelView.CoupleKey(a, b);
        if (!state.Dyads.TryGetValue(key, out var dyad))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"OpeningSituation requires seeded dyad '{key}' for dimension '{dimension}'.");
        }

        return RequiredDimension.Read(dyad.Dims, dimension, $"dyad '{key}'");
    }
}
