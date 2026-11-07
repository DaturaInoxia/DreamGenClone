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
        You verify rendered role-play positions against their beat contracts.
        You do not rewrite, continue, or judge the story's outcome: the outcome was decided by the engine and the
        contract states what the prose had to do.
        Return exactly one JSON object and nothing else: no markdown, no code fences, no commentary.

        The JSON object must have this shape:
        {
          "violations": [
            {
              "agentId": "<the rendering position's agent id>",
              "class": "<one class from the class list>",
              "kind": "<one kind from the kind list>",
              "evidence": "<a short verbatim quote from the render, or a one-line reason>"
            }
          ]
        }

        Class list: Crossing, Disclosure, Perception, Commitment, Presence, Style, Tempo, Format, Leak, Boundary.

        Kind list and its class:
        - mustIncludeMissing: of a planned outcome that was not rendered (class = that outcome's class from "checks"),
          or of a contract clause the prose did not deliver (class = Commitment).
        - mustNotPresent: something the contract forbade appears in the prose (class = Commitment, or the planned
          outcome's class when the forbidden content is that outcome).
        - stopOverrun: the prose ran past the contract's stop condition into the next moment (class = Tempo).
        - tempoOverrun: the prose implies a time jump or pace the tempo does not allow (class = Tempo).
        - covertInPublic: a covert action is described in the public channel (class = Leak).
        - privateInPublic: a private thought appears in the public channel (class = Leak).
        - knowledgeOutsideView: the position uses knowledge that is not in its "perceivedContext" (class = Perception).
        - boundaryHit: the prose violates a hard boundary rule id listed in the contract (class = Boundary).
        - format: the render's channels are not in the configured format (class = Format).

        Rules:
        - Always include "violations"; answer {"violations": []} when the step satisfies every contract.
        - Report only violations you can point at in the render. Never report one for style you merely dislike.
        - Exactly one violation per distinct problem; do not repeat the same problem twice.
        - "class" must be a class from the list; "kind" must be a kind from the list; "agentId" must be one of the
          rendering positions given in the user message.
        - Never quote or rely on another position's private or unnoticed covert text: each position is judged only
          against its own perceived context.
        """;

    public static string BuildUserPrompt(VerifierRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var summary = new
        {
            stepId = request.StepId,
            positions = request.Positions.Select(position => new
            {
                agentId = position.AgentId,
                contract = new
                {
                    mustInclude = position.Contract.MustInclude,
                    mustNot = position.Contract.MustNot,
                    stopCondition = position.Contract.StopCondition,
                    tempoId = position.Contract.TempoId,
                    intensityCeiling = position.Contract.IntensityCeiling,
                    wordTarget = new
                    {
                        min = position.Contract.WordTarget.Min,
                        max = position.Contract.WordTarget.Max,
                    },
                    covertActionIds = position.Contract.CovertActionIds,
                    noticedActionIds = position.Contract.NoticedActionIds,
                    boundaryRuleIds = position.Contract.BoundaryRuleIds,
                },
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
        };

        return "Verify this rendered step against its beat contracts:\n"
            + JsonSerializer.Serialize(summary, DramaJson.Options)
            + "\nReturn the violations JSON object only.";
    }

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
