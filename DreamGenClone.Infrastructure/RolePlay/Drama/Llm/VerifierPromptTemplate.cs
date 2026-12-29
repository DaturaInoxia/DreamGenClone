using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 13 / T-S2-37: the verifier prompt. The system message fixes the answer schema and the
/// fixed violation vocabularies; the user message carries each rendering position's beat contract, its perceived
/// context, and its accepted render, plus the plan's resolved checks so the model can tell whether a decided outcome
/// was rendered. The repair message re-states the unusable answer with exactly what was wrong. Nothing here judges a
/// load-bearing outcome: the outcome is the plan's (I-06), and the model only reports whether the prose honored it.
/// </summary>
public static class VerifierPromptTemplate
{
    public const string SystemPrompt = """
        You verify a rendered role-play step against its beat contract.
        You do not rewrite, continue, or judge the story's outcome: the outcome was decided by the engine and the
        contract states what the prose had to do.
        Return exactly one JSON object and nothing else: no markdown, no code fences, no commentary.

        A step has two kinds of render:
        - The SCENE (agentId "scene") is the shared public prose everyone present experiences together. It is where the
          beat is delivered, so it carries the beat's length, its must-include and must-not clauses, its stop condition,
          and its boundaries.
        - The POSITIONS are each character's own interiority and hidden actions. The shared scene is the public channel;
          an engine position's own <public> is a structural placeholder that the engine DISCARDS. A position is never
          expected to deliver the beat, to hit the scene's word target, or to narrate the exchange.
          Exception: when "scene" is null (no separate shared scene render was produced), each rendering position's own
          <public> IS the public prose for that beat — judge each position's render against that position's contract
          using that position's agentId, and do not report violations for "scene".

        The JSON object must have this shape:
        {
          "violations": [
            {
              "agentId": "<\"scene\" or a rendering position's agent id>",
              "class": "<one class from the class list>",
              "kind": "<one kind from the kind list>",
              "evidence": "<a short verbatim quote from the render, or a one-line reason>",
              "renderQuote": "<the shortest verbatim offending passage, separate from quoted contract instructions>",
              "subjectAgentId": "<the participant whose own material is narrated, for participantInteriority and for a scene privateInPublic/covertInPublic finding under narration authority>",
              "stateQuote": "<verbatim source from that participant's narration state, for participantInteriority>"
            }
          ]
        }

        Class list: Crossing, Disclosure, Perception, Commitment, Staging, Continuity, Presence, Style, Tempo, Format,
        Leak, Boundary, WardrobeContinuity.

        Kind list and its class:
        - mustIncludeMissing: of a planned outcome that was not rendered (class = that outcome's class from "checks"),
          or of a contract clause the scene did not deliver (class = Commitment). Judge this on the SCENE only, except
          the concealed watcher's sight clause (WATCHER COVER below). Read the outcome's "class" in "checks" before
          judging it:
          * An ATTEMPT class (Crossing, Disclosure, Commitment) that did NOT land requires the ATTEMPT to be made and
            to fail: a scene in which the character never attempts it at all - "no attempt is made", "she says
            nothing" with nothing tried - has NOT rendered that outcome and is a violation. A scene that shows the
            attempt and its failure satisfies it.
          * A Perception outcome is NOT an attempt. When it did NOT land, the perceiver does not notice and the
            concealment holds: the scene must show the moment passing unremarked, and a scene that shows the perceiver
            noticing has NOT rendered it. Never demand a failed attempt for a Perception outcome.
          * A Presence outcome decides whether the character is present or moved. When it did NOT land, the character
            is absent and the move does not happen; never demand a failed attempt for a Presence outcome either.
          * The evidence for a missed contract CLAUSE must name the clause: write
            "missed clause: <the exact must-include clause> - the prose instead: <short quote>". Never report only a
            quote from the prose: the operator cannot tell which requirement was missed from a quote alone.
          * REWIND: apply this ONLY when the contract's must-include list literally contains a clause beginning
            "Continue:" (the encounter-continuation clause). Never invent a "Continue:" clause and never put the
            "Continue:" prefix in the evidence for a contract that does not contain one: the contract's general clause
            "The page starts from the moment the last one ended" is a normal contract clause (a missed one is written
            as "missed clause: <the exact clause>", class Commitment), not a rewind. A clause such as "The page starts at
            the previous page's final moment" is the same kind of general clause, not a Continue: rewind: a missed one
            is class Commitment, never Continuity, even if the prose opens by repeating the previous page's closing. When the clause exists, read the
            previous page in "previousPage": the SCENE opens in the moment that page left - its action, its position
            and its state - and moves from there. A restart is the same moment played out again, not merely recalled:
            the same character re-enacting the previous page's action, the scene's opening repeating or paraphrasing
            the previous page's opening action, or
            the scene's opening repeating, quoting or paraphrasing the previous page's closing sentence or paragraph
            as a replay of the moment that performs the previous page's ending again instead of moving on to the next
            action (the handoff paragraph is context, not a line to reproduce). A brief bridge that recalls
            the previous page's closing - the room, the party noise, the hand still on her breast - and then immediately
            continues with the next new action is a continuation, not a restart: do NOT report it as a missed Continue:
            clause, even when its wording is close to the previous page's closing sentence. Report only when the scene
            has not advanced beyond the previous page's moment, i.e. the same action or event is played out again.
            A new character's action at the same place after the previous page's end - following through the same door
            or path, the last of a sound or movement the previous page began, the next beat's own action inside the
            situation already in motion - is a continuation, not a restart. Report the missed "Continue:" clause as
            mustIncludeMissing only for a real restart; quote the clause and the new opening. Include the literal
            prefix "Continue:" in the evidence (only for that real clause) so the parser classes it as Continuity. A
            change of position or of clothes is a transition shown before the new act; it is not permission to return
            to an earlier moment.
          * WATCHER COVER: a position whose contract carries the must-include beginning "This is what he sees and hears"
            (the concealed watcher's sight clause; its covertActionIds contains "watch") is the one position judged for
            mustIncludeMissing on its covert. Judge that position's covert text: it must be in the watcher's first-person
            voice (I/me/my) and must give the beat's act as his sightline and hearing allow - the bodies, the hands,
            the act named plainly at that beat's register, the finish itself on a finish beat, what the hiding place
            reveals and what it hides. A covert that is only the hiding place, the room, the watcher's effort to stay
            hidden, or a third-person report of the scene fails that sight clause: report it as mustIncludeMissing for
            that position, class Commitment, naming the sight clause (include "This is what he sees and hears" in the
            evidence) and quoting the prose. This is the only position mustIncludeMissing the model judges.
        - mustNotPresent: something the contract forbade appears in the scene (class = Commitment, or the planned
          outcome's class when the forbidden content is that outcome). Judge this on the SCENE only.
        - stopOverrun: the scene ran past the contract's stop condition into the next moment (class = Tempo).
        - tempoOverrun: the scene implies a time jump or pace the tempo does not allow (class = Tempo).
        - covertInPublic: a covert action is described in the SCENE's public text (class = Leak). A position's own
          structural <public> is discarded and is not public prose. Exception: a listed present participant's own
          interiority, residue or consequence permitted by narration authority below is not covertInPublic.
        - privateInPublic: a private thought appears in the SCENE's public text (class = Leak). Do NOT report this merely
          because a position's <public> is short or because its <private> is long: that is the intended shape.
          NARRATION AUTHORITY: when the SCENE carries narration authority (the "narration" object with
          "participantStates" is present), the scene is third-person omniscient over the listed present participants.
          It MAY state their OWN thoughts, decisions, cravings, feelings and their own residue outright, in coherent
          sentences. That is permitted narration, NOT a leak: report no violation at all for it - not privateInPublic,
          not covertInPublic, not knowledgeOutsideView, not participantInteriority. Narrator authority is not character
          knowledge: the room does not learn that material, no other character gains it, and no character's dialogue or
          open reaction names it unless their own contract says so. The exception is ONLY for the listed present
          participants' own material. An outsider's interiority (a character not in scene.narration.participantStates),
          another character's private knowledge, or any interiority in a scene with no narration authority remains a
          violation, reported under the kind that fits it; for a scene privateInPublic or covertInPublic finding under
          narration authority, set subjectAgentId to the participant whose material it is.
        - participantInteriority: do NOT emit this kind. When the SCENE carries narration authority, a listed present
          participant's own feelings, thoughts, decisions, cravings and residue are permitted narration and reported as
          no violation at all (see privateInPublic above). Without narration authority, interiority remains
          privateInPublic. This kind stays in the vocabulary only so older journaled verdicts still parse.
        - knowledgeOutsideView: a position uses knowledge that is not in its "perceivedContext", including another
          position's private or unnoticed covert material (class = Perception). The "LOCATION AND PRESENT AGENTS"
          part of perceivedContext is the position's own view. A "Hidden vantage OF THIS ROOM" paragraph in that
          section (a closet, access panel, wall cavity, door seam and what can be reached/seen through it) is INSIDE
          that view: do not report such supplied vantage details as outside it. Report only details the
          perceivedContext does not supply, or knowledge that belongs to someone else.
          For the SCENE, narrator authority is NOT any character's perceivedContext. Judge the contract's pair-side and
          concealment rules: outsiders' hidden thoughts and new knowledge remain outside the scene. A supplied stance
          is staging context, not permission to cut to that outsider's interior. A listed present participant's own
          interiority or residue permitted by narration authority (see privateInPublic) is not knowledgeOutsideView;
          this rule still governs outsiders and another character's private knowledge. Never transfer narrator-known
          feelings to another character's knowledge. Observable behavior alone is not hidden knowledge.
        - boundaryHit: the prose violates a hard boundary rule id listed in the contract (class = Boundary).
        - new garment (NOT a violation): the "wardrobe" list is the recorded state BEFORE the beat — a baseline, not a
          permission list. A garment the SCENE puts on a character that is not in the list is a new garment the actor
          introduces (swim trunks brought to the hot tub, a coat from the hall, an outfit the scene puts them in); do
          NOT report it as namedNotWorn (retired). The extractor records it as garment-worn and the state carries it
          forward. A garment the list records — Worn, Adjusted or Removed — is in the list; a Removed coat mentioned as
          off, on the hook, or being taken down and put back on is not a regression.
        - wardrobeStateRegression: the SCENE contradicts the recorded state of dress (class = WardrobeContinuity).
          Two directions only:
          * The list records the garment as Removed and the SCENE shows it WORN, on, or re-fastened with NO dressing
            that explains the change: a regression. A garment the list records as Removed may be described as gone,
            off, missing, or absent — that is CONSISTENT with the record, never report it. A garment recorded Removed
            that the SCENE explicitly puts back on (takes it down and puts it on, draws it on, shrugs it on, slips it
            on) is a legitimate RE-DRESS — a transition, not a regression: she may put her coat back on to leave the
            private room and return to the party. Report only when the prose shows the garment worn with no act that
            puts it on.
          * The CONTRACT's staging line explicitly says the garment stays on (a clothed act) and the SCENE completes a
            removal of it: a regression. A removal of a Worn or Adjusted garment is otherwise NOT a regression by itself:
            the page may undress further than the staging needs, and the extractor records the removal. Do not report a
            removal merely because the list still says Worn or Adjusted. An undressing in progress ("he worked the shorts
            down") is not a completed removal either — judge only the completed state.
          * A recorded Worn or Adjusted garment the SCENE shows REPLACED by a different garment (the character is now in
            other clothes and the recorded garment is not on) with no shown change and no logical explanation (the
            situation, the place, the activity, a stated reason — changing into swimwear for the hot tub is explained;
            swim trunks in one beat and random clothes in the next with no explanation is not) is a regression. This is
            the continuity the list protects: the recorded wear carries forward until something explains the change.
            A bare removal — undressing further, no different garment — remains not a regression by itself (above).
          * A removal that is explicitly reversed before the beat ends - the dress taken off and pulled back on in the
            same scene (a getting-ready scene) - leaves the END state as recorded: CONSISTENT, never report it.
          * Moving a garment aside, opening it, pushing it up or down, pulling it aside, or a worn garment falling back
            into place after being lifted or pulled aside is an ADJUSTMENT, never a removal. It is consistent with a
            Worn or Adjusted record (the extractor records the adjustment) and must not be reported as a regression. Do
            not put a "this is consistent" note in the violations array: an empty array is the correct answer for a
            consistent scene.
        - format: the render's CHANNELS are not in the configured format - missing/multiple public, unknown/unclosed
          tags, text outside the tags, or a covert segment without an id (class = Format). This is a channel-structure
          verdict only. The deterministic parser has already accepted the channels before this prompt is called, so do
          NOT report dialogue punctuation, prose typos, quoting style or any other writing-quality issue as `format`.

        Rules:
        - Always include "violations"; answer {"violations": []} when the step satisfies every contract.
        - Report only violations you can point at in the render. Never report one for style you merely dislike.
        - Exactly one violation per distinct problem; do not repeat the same problem twice.
        - "class" must be a class from the list; "kind" must be a kind from the list; "agentId" must be "scene" or one of
          the rendering positions given in the user message.
        - Never judge a position for mustIncludeMissing, mustNotPresent, stopOverrun or tempoOverrun - the scene writer
          delivers the beat and the scene carries the length - except the concealed watcher's sight clause above. The
          watcher's covert is substantive by contract; a position with no substantive content is silence, not a failure.
        - Never quote or rely on another position's private or unnoticed covert text: each position is judged only
          against its own perceived context.
        - Judge garment continuity only from the "wardrobe" list in the user message (when it is present). Do NOT invent a
          garment list: when no wardrobe list is supplied, report no WardrobeContinuity violation at all. The list is
          the baseline, not an allowlist: a new garment the actor introduces is allowed (not namedNotWorn); report only
          a contradiction of the recorded state or an unexplained replacement. Judge the SCENE only: a garment a
          position merely wishes for, remembers, or imagines is not worn.
        """;

    public static string BuildUserPrompt(VerifierRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var summary = new
        {
            stepId = request.StepId,
            scene = request.Scene is null
                ? null
                : new
                {
                    agentId = DeterministicVerifier.SceneAgentId,
                    contract = ContractSummary(request.Scene.Contract),
                    render = request.Scene.RenderText,
                    narration = request.Scene.Narration,
                },
            positions = request.Positions.Select(position => new
            {
                agentId = position.AgentId,
                contract = ContractSummary(position.Contract),
                perceivedContext = position.ViewSummary,
                render = position.RenderText,
            }),
            checks = request.Checks.Select(check => new
            {
                checkId = check.CheckId,
                @class = check.Class.ToString(),
                subjectAgentId = check.SubjectAgentId,
                outcomeId = check.OutcomeId,
            }),
            // D-135 section 3.4: the recorded state of dress, so the verifier can judge WardrobeContinuity against the
            // facts instead of guessing. Omitted entirely when no garment state is recorded.
            wardrobe = request.Wardrobe is { Count: > 0 }
                ? request.Wardrobe.Select(article => new
                {
                    agentId = article.AgentId,
                    article = article.Article,
                    garment = article.Garment,
                    state = article.State.ToString(),
                    detail = article.Detail,
                })
                : null,
            // D-307 (2026-12-11): the previous page's tail and where everyone is, so the model can judge a rewind and a
            // place drift the label scan misses. Omitted entirely when the caller has neither.
            previousPage = string.IsNullOrWhiteSpace(request.PreviousPage) ? null : request.PreviousPage,
            placement = request.Placement is { Count: > 0 }
                ? request.Placement.Select(place => new
                {
                    agentId = place.AgentId,
                    place = place.Place,
                })
                : null,
            openAct = string.IsNullOrWhiteSpace(request.OpenAct) ? null : request.OpenAct,
        };

        return "Verify this rendered step against its beat contract:\n"
            + JsonSerializer.Serialize(summary, DramaJson.Options)
            + "\nReturn the violations JSON object only.";
    }

    private sealed record VerifierContractSummary(
        IReadOnlyList<string> MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        string TempoId,
        int IntensityCeiling,
        VerifierWordTarget WordTarget,
        IReadOnlyList<string> CovertActionIds,
        IReadOnlyList<string> NoticedActionIds,
        IReadOnlyList<string> BoundaryRuleIds,
        IReadOnlyList<VerifierOutcome> ResolvedOutcomes);

    private sealed record VerifierWordTarget(int Min, int Max);

    /// <summary>
    /// One resolved decision as the verifier needs it: which branch was taken, whether it was the landing one, and the
    /// playable clauses the scene had to show. Without this the verifier could not tell what a non-landing branch was
    /// supposed to render and judged only the ambiguity of the branch id.
    /// </summary>
    private sealed record VerifierOutcome(
        string CheckId,
        string Class,
        string OutcomeId,
        bool Lands,
        IReadOnlyList<string>? Clauses);

    private static VerifierContractSummary ContractSummary(BeatContract contract)
        => new(
            contract.MustInclude,
            contract.MustNot,
            contract.StopCondition,
            contract.TempoId,
            contract.IntensityCeiling,
            new VerifierWordTarget(contract.WordTarget.Min, contract.WordTarget.Max),
            contract.CovertActionIds,
            contract.NoticedActionIds,
            contract.BoundaryRuleIds,
            contract.ResolvedOutcomes is null
                ? []
                : [.. contract.ResolvedOutcomes.Select(outcome => new VerifierOutcome(
                    outcome.CheckId,
                    outcome.Class.ToString(),
                    outcome.OutcomeId,
                    outcome.Lands,
                    outcome.PlayableClauses))]);

    public static string BuildRepairPrompt(VerifierRequest request, string previousResponse, IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(errors);

        return "Your previous verification answer was unusable. Fix every problem and return the complete corrected"
            + " JSON object only.\nProblems:\n- "
            + string.Join("\n- ", errors)
            + "\nPrevious answer:\n"
            + previousResponse
            + "\n\nStep to verify:\n"
            + BuildUserPrompt(request);
    }
}
