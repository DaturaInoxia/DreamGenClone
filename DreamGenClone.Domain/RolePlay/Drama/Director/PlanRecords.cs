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
/// ARCHITECTURE-V2 section 11.4/12.3: one check the plan resolved for the position whose contract this is. The branch the
/// check took is the decision the writer must express; <see cref="Lands"/> is true when the taken branch is the storylet's
/// first (the attempt succeeds) and false when it is the alternative (the attempt does not land). The render prompt states
/// this outcome explicitly and the contract's must-include clauses are the taken branch's clauses COMPOSED with the
/// beat's own action: the action is never dropped, and for a non-landing attempt it is issued in its qualified form
/// ("tries ... and is refused") rather than asserted as the success template said. <see cref="Clauses"/> is everything
/// the writer is told to render for this branch (the branch's own clauses plus the class-specific playable clause), so
/// the extraction request can describe what "realized" looks like without the extractor having to infer it from an
/// outcome id. <see cref="PlayableClauses"/> is only the class-specific clause: it is rendered as the resolved branch's
/// instruction and is deliberately not part of <see cref="BeatContract.MustInclude"/>, whose lexical term check would
/// otherwise reject a scene that depicts the act without repeating the clause's abstract vocabulary. A Perception
/// playable clause is composed (the actor's behaviour plus the non-noticing) so neither half can be dropped.
/// </summary>
public sealed record ContractOutcome(
    string CheckId,
    OutcomeClass Class,
    string OutcomeId,
    string? AlternativeOutcomeId,
    bool Lands,
    IReadOnlyList<string>? Clauses = null,
    IReadOnlyList<string>? PlayableClauses = null);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>BeatContract</c>: the one-render beat contract for one position — what the render must
/// include, must not include, where it stops, the tempo word band, the intensity ceiling, the covert actions the
/// position authors, the covert actions it noticed, the hard boundary ids its text must respect, and the resolved check
/// outcomes the position's render must express.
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
    IReadOnlyList<string> BoundaryRuleIds,
    IReadOnlyList<ContractOutcome>? ResolvedOutcomes = null);

/// <summary>ARCHITECTURE-V2 section 9 <c>PositionPlan</c>: one rendering position (an engine agent or the operator).</summary>
public sealed record PositionPlan(string AgentId, AgentControl Control, BeatContract Contract);

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>StepPlan</c>: everything stage 4 decides for one step. It is pure data; the
/// orchestrator assembles it from the world advance, the selection, the checks, the contracts, and the intensity rung.
/// <para>
/// <see cref="SceneLocationId"/> is the amended 2026-11-10 field (ARCHITECTURE-V2 section 16.1 rule 1): the place the beat
/// happens in, resolved once by selection (the storylet's declared <c>location</c>, else the initiator's place) and then
/// used by the scene prompt, the position prompts, the verifier, the close and the journal. It is deliberately part of
/// the plan and not re-derived at render time: the render-time derivation is how session <c>2922374f</c> described a
/// different room from the one the beat committed in.
/// </para>
/// <para>
/// <see cref="ArrivedAgentIds"/> is the other half of section 16.1 rule 3: the bound agents the beat's own declared
/// <c>move</c>/<c>move_to</c> effects bring into that place. The scene's cast includes them, and the movements commit with
/// the beat, so a gather beat is legal without teleporting anyone silently.
/// </para>
/// </summary>
public sealed record StepPlan(
    string StepId,
    int StepIndex,
    int ClockStart,
    int ClockEnd,
    string StoryletId,
    int StoryletVersion,
    string SceneLocationId,
    IReadOnlyList<string> ArrivedAgentIds,
    SortedDictionary<string, string> RoleBindings,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<PositionPlan> Positions,
    int Rung,
    string TempoId,
    IReadOnlyList<RngDraw> Draws);

/// <summary>
/// B-170 DATA-MODEL section 8 <c>EligibilityReport.candidates</c>: one gathered candidate with every salience term and
/// the names of the predicates it failed (empty when eligible). <see cref="Salience"/> is exactly the product of
/// ARCHITECTURE-V2 section 11.2's live terms — intention strength x interest x envelope fit x tendency bias (the optional
/// outline bias is absent, section 11.13) — with no sixth term.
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
