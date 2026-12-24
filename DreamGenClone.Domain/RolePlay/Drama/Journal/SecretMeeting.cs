using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-063, Q3 (2026-11-26): WHEN SHE CHOOSES SECRECY, THE STATE SAYS SO. The operator's answer was "write it at commit, so discovery
/// risk is computable", and this is the commit half: a <c>decided</c> whose <c>mode</c> is <c>secret</c> writes a pair-level
/// <c>secret-meeting</c> for the same two agents.
/// <para>
/// <b>Why not <c>concealed</c>, which is what the handoff named.</b> That fact hides ONE character from the room - its own
/// description says he is not sighted while it is in force - so writing it for the wife would make her invisible to the husband for
/// the rest of the night, which is the opposite of the risk this is meant to express. A secret meeting is a pair state, and it is
/// what discovery risk reads.
/// </para>
/// <para>
/// It is a FOLD, not a plan effect: her mode can come from the extraction (what she chose on the page) or from the plan, and either
/// way the meeting is the same fact. It never duplicates: one meeting per pair per night.
/// </para>
/// </summary>
public static class SecretMeeting
{
    /// <summary>The fact a secret choice commits.</summary>
    public const string FactType = "secret-meeting";

    /// <summary>The mode on <c>decided</c> that means secrecy.</summary>
    public const string SecretMode = "secret";

    /// <summary>
    /// D-298 (2026-12-09): a DEFERRED answer is an appointment, not just a secrecy state. The prose in session `6dfc7865`
    /// step 17 said *"when the house is quiet and she's had an hour to think"* and the engine kept playing the same
    /// approach; the fact carried no time. A deferred answer now writes <c>atMinute</c> (the decision minute plus this
    /// authored EngineSettings.advanceResponse.deferralMinutes, and the selector holds the approach in
    /// <c>EncounterPhase.Deferred</c> until the clock reaches it.
    /// </summary>

    /// <summary>The decisions the fold wrote, as facts to append to the committed set.</summary>
    public static IReadOnlyList<ExtractedFact> Fold(
        IReadOnlyList<ExtractedFact> facts,
        IReadOnlyList<Fact> committedFacts,
        int? clockMinute = null,
        int? deferralMinutes = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(committedFacts);

        var existing = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in committedFacts)
        {
            if (string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var wife) && wife is string first
                && fact.Args.TryGetValue("b", out var other) && other is string second)
            {
                existing.Add(Key(first, second));
            }
        }

        var added = new List<ExtractedFact>();
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "decided", StringComparison.Ordinal)
                || !fact.Args.TryGetValue("mode", out var mode)
                || mode is not string modeTag
                || !string.Equals(modeTag, SecretMode, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var wife = fact.Args.TryGetValue("b", out var b) && b is string be ? be : fact.AgentId;
            var other = fact.Args.TryGetValue("a", out var a) && a is string ae ? ae : fact.AgentId;
            if (string.Equals(wife, other, StringComparison.Ordinal))
            {
                continue;
            }

            if (!existing.Add(Key(wife, other)))
            {
                continue;
            }

            var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = wife,
                ["b"] = other,
            };
            if (fact.Args.TryGetValue("place", out var place) && place is string placeText && !string.IsNullOrWhiteSpace(placeText))
            {
                args["place"] = placeText;
            }

            // D-298/D-527: deferred answers use the authored interval; missing clock/configuration is a named failure.
            if (fact.Args.TryGetValue("answer", out var answer)
                && answer is string answerText
                && string.Equals(answerText, "deferred", StringComparison.OrdinalIgnoreCase))
            {
                if (clockMinute is null || deferralMinutes is null or <= 0)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        "A deferred secret meeting requires the story clock and EngineSettings.advanceResponse.deferralMinutes.");
                }

                args["atMinute"] = clockMinute.Value + deferralMinutes.Value;
            }

            added.Add(new ExtractedFact(
                wife,
                FactType,
                FactProvenance.Engine,
                "Private",
                null,
                args,
                1.0m,
                "the mode she chose was secrecy"));
        }

        return added;
    }

    private static string Key(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? $"{a}|{b}" : $"{b}|{a}";
}
