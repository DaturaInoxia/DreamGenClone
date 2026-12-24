using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B5 (2026-11-28, session 4b579265, `OM-FAMILY-DESIGN` section 4): THE REGISTER. The same move reads differently from a
/// dominant man, a charmer, an awkward man and a vulnerable one, and a clause that says only "he proposes" leaves the writer to
/// invent the voice. The register is resolved HERE, from the other man's own dimensions, and written into the contract as one
/// instruction.
/// <para>
/// It is deliberately dimension-driven rather than preset-driven: the preset picks the starting numbers, and the numbers are what
/// the night actually has by the time the beat runs (a vulnerable man who has been landing all night is not a vulnerable man by
/// beat 20). Reading the preset would make the register a label; reading the dimensions makes it a state.
/// </para>
/// </summary>
public static class RegisterClause
{
    /// <summary>The om acts whose clause names a register.</summary>
    public static bool Applies(string storyletId)
        => storyletId is "om.proposition" or "om.flirt" or "om.leading-question" or "om.claim";

    /// <summary>
    /// The one-line register instruction for the man who is speaking, or null when no man is present. A present agent must
    /// have every required dimension; incomplete state is a configuration error, not an invented voice.
    /// </summary>
    public static string? Of(AgentRuntime? other)
    {
        if (other is null)
        {
            return null;
        }

        var assertiveness = RequiredDimension.Read(other.Dims, "disposition.assertiveness", other.AgentId);
        var selfRegard = RequiredDimension.Read(other.Dims, "disposition.selfRegard", other.AgentId);
        var sexualConfidence = RequiredDimension.Read(other.Dims, "sex.sexualConfidence", other.AgentId);
        var confidence = RequiredDimension.Read(other.Dims, "affect.confidence", other.AgentId);

        // Assertiveness decides the SHAPE of the ask; the self-regard family decides whether it costs him anything. The order is
        // the design's own order, most assertive first.
        if (assertiveness >= 65m)
        {
            // D-070 (2026-11-26): "no question mark where a statement belongs" was read by the writer as "never ask", so an act
            // whose whole clause is "He asks ONE question" came back with a statement - and, worse, with a named act. The register
            // describes the TONE of the ask; the beat's own clause decides whether there is an ask at all.
            return "HOW HE ASKS - declarative in tone: he says the thing plainly and then waits. No hedging, no second "
                + "sentence that softens it. When the beat's clause says he ASKS, it is still a question put to her - ask it "
                + "plainly, but the question mark stays. His certainty is the pressure.";
        }

        if (assertiveness >= 45m)
        {
            return "HOW HE ASKS - oblique but unmistakable: he makes it a question she can answer without admitting anything - "
                + "the door is open and named only by the way he leaves it open. Charming, never blunt.";
        }

        if (selfRegard >= 50m || sexualConfidence >= 55m)
        {
            return "HOW HE ASKS - honest and exposed: he says it knowing it costs him something, and the page shows the cost - "
                + "a beat too long, a hand he does not know what to do with. Not confident, not fumbling: brave.";
        }

        if (confidence < 40m || assertiveness < 25m)
        {
            return "HOW HE ASKS - fumbled: half-said, corrected once or twice, then said again worse. He may be rescued by her or "
                + "not at all, and the failure is in the saying, never in what he meant.";
        }

        return "HOW HE ASKS - too fast and too much: he says it before she is ready, walks it back, and tries a second time with "
            + "less. The eagerness is the register.";
    }
}
