using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// B-170 DATA-MODEL 5.2/5.5: the propensity of one resolved check, split so the <c>DramaCheckResolved</c> event can
/// report the terms (DATA-MODEL 13): the CEL value before any session scaling, the crossing scale that was applied
/// (<c>1</c> for non-crossing checks), and the effective propensity the draw compared against.
/// </summary>
public sealed record PropensityTerms(decimal Raw, decimal Scale, decimal Effective);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>ResolvedCheck</c>: one load-bearing check resolved from CEL state and a <c>checks</c>
/// draw. The chosen <see cref="OutcomeId"/> names a branch of the storylet's catalog check.
/// </summary>
public sealed record ResolvedCheck(
    string CheckId,
    OutcomeClass Class,
    string SubjectAgentId,
    PropensityTerms Propensity,
    decimal Draw,
    string OutcomeId);

/// <summary>
/// One noticing check (ARCHITECTURE-V2 section 11 item 4): whether <see cref="ObserverAgentId"/> noticed the covert
/// action. Draws come from the <c>noticing</c> stream.
/// </summary>
public sealed record ResolvedNoticing(
    string ActionId,
    string ObserverAgentId,
    decimal Propensity,
    decimal Draw,
    bool Noticed);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>BeatContract</c>: the one-render beat contract for one position — what the render must
/// include, must not include, where it stops, the tempo word band, the intensity ceiling, the covert actions the
/// position authors, the covert actions it noticed, and the hard boundary ids its text must respect.
/// </summary>
public sealed record BeatContract(
    string AgentId,
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    string StopCondition,
    string TempoId,
    int IntensityCeiling,
    WordRange WordTarget,
    IReadOnlyList<string> CovertActionIds,
    IReadOnlyList<string> NoticedActionIds,
    IReadOnlyList<string> BoundaryRuleIds);

/// <summary>ARCHITECTURE-V2 section 9 <c>PositionPlan</c>: one rendering position (an engine agent or the operator).</summary>
public sealed record PositionPlan(string AgentId, AgentControl Control, BeatContract Contract);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>StepPlan</c>: everything stage 4 decides for one step. It is pure data; the
/// orchestrator assembles it from the world advance, the selection, the checks, the contracts, and the intensity rung.
/// </summary>
public sealed record StepPlan(
    string StepId,
    int StepIndex,
    int ClockStart,
    int ClockEnd,
    string StoryletId,
    int StoryletVersion,
    SortedDictionary<string, string> RoleBindings,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<PositionPlan> Positions,
    int Rung,
    string TempoId,
    IReadOnlyList<RngDraw> Draws);

/// <summary>
/// B-170 DATA-MODEL section 8 <c>EligibilityReport.candidates</c>: one gathered candidate with every salience term and
/// the names of the predicates it failed (empty when eligible). <see cref="Salience"/> is the product of the terms.
/// </summary>
public sealed record EligibilityCandidate(
    string StoryletId,
    IReadOnlyDictionary<string, string> Bindings,
    bool Eligible,
    IReadOnlyList<string> Failed,
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience);

/// <summary>
/// B-170 DATA-MODEL section 8 <c>EligibilityReport</c>: every candidate that was gathered, whether it was eligible, and
/// the storylet that was drawn (<c>null</c> when none was). It is journaled as <c>DramaSteps.EligibilityJson</c>.
/// </summary>
public sealed record EligibilityReport(IReadOnlyList<EligibilityCandidate> Candidates, string? Drawn);

/// <summary>
/// The cooldown keys the engine writes and reads (DATA-MODEL 3.2 <c>Storylet.cooldown.scope</c>). Effects may write
/// their own keys with the <c>cooldown()</c> effect; the keys below are the ones a storylet's declared cooldown uses,
/// so the commit that plays a storylet and the selection that filters on it always agree.
/// </summary>
public static class CooldownKeys
{
    public static string Storylet(string storyletId) => $"storylet:{storyletId}";

    public static string Binding(string storyletId, string agentId) => $"binding:{storyletId}:{agentId}";

    public static string Tag(string tag) => $"tag:{tag}";

    /// <summary>The keys one storylet's declared cooldown covers, in deterministic order.</summary>
    public static IReadOnlyList<string> For(StoryletCooldown cooldown, string storyletId, string? initiatorAgentId)
    {
        ArgumentNullException.ThrowIfNull(cooldown);

        switch (cooldown.Scope)
        {
            case StoryletScope:
                return [Storylet(storyletId)];

            case BindingScope:
                if (initiatorAgentId is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='Storylet', EntryId='{storyletId}' field 'cooldown.scope': a Binding-scoped cooldown needs a character initiator, not World.");
                }

                return [Binding(storyletId, initiatorAgentId)];

            case TagScope tag:
                return [Tag(tag.Tag)];

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='Storylet', EntryId='{storyletId}' field 'cooldown.scope': unknown scope '{cooldown.Scope.GetType().Name}'.");
        }
    }
}
