using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14 / T-S2-38: the extraction prompt. The system message fixes the answer schema; the
/// user message carries the plan's decided outcomes, the pinned load-bearing fact types with their argument schemas and
/// extraction hints (DATA-MODEL 3.2 <c>FactType.extractionHint</c>), and every position's rendered channels. The model
/// confirms planned outcomes (by <c>plannedCheckId</c>) and reports prose-originated load-bearing facts; it never
/// invents a texture fact (texture extraction is S3) and never decides an outcome (I-06).
/// </summary>
public static class ExtractionPromptTemplate
{
    public const string SystemPrompt = """
        You extract load-bearing facts from rendered role-play positions.
        You read prose that is already written. You never continue the story, never re-judge the outcome, and never
        invent facts the prose does not state.
        Return exactly one JSON object and nothing else: no markdown, no code fences, no commentary.

        The JSON object must have this shape:
        {
          "facts": [
            {
              "agentId": "<the rendering position the fact came from>",
              "factTypeId": "<a factTypeId from the fact type list>",
              "plannedCheckId": "<a checkId from the checks list, or null>",
              "args": { "<argument name>": "<string or number>" },
              "channel": "Public" | "Covert" | "Private",
              "confidence": 0.0,
              "evidenceSpan": "<a short verbatim quote from the render>"
            }
          ]
        }

        Rules:
        - Always include "facts"; answer {"facts": []} when the render originates no load-bearing fact.
        - Every factTypeId must be one of the listed fact types, and every fact must fill each argument marked
          required, using the declared type: numbers as JSON numbers, everything else as JSON strings.
        - Set plannedCheckId only when the prose realizes that planned check. Use the check's own subject agent for it.
        - plannedCheckId is null for a fact the prose originated on its own. That is allowed and it is reported, not
          suppressed.
        - "channel" is where the prose states it: Public, Covert, or Private. Never report a covert fact as Public.
        - "confidence" is 0..1. "evidenceSpan" is required: the shortest verbatim passage that states the fact.
        - Report one fact per distinct event; do not restate the same fact per position.
        - Never infer facts from what is missing, from earlier steps, or from your own expectations.
        - Report a fact only when the prose shows it happening between characters. Never report one from a rule of a
          game, an idiom, a joke, a hypothetical, a memory of an earlier scene, or from atmosphere and mood. A line like
          "ante's a secret this round" is a rule, not someone telling a secret.
        """;

    public static string BuildUserPrompt(ExtractionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var summary = new
        {
            stepId = request.StepId,
            stepIndex = request.StepIndex,
            clockMinute = request.ClockMinute,
            checks = request.Checks.Select(check => new
            {
                checkId = check.CheckId,
                @class = check.Class.ToString(),
                subjectAgentId = check.SubjectAgentId,
                outcomeId = check.OutcomeId,
            }),
            factTypes = request.FactTypes.Select(entry => new
            {
                factTypeId = entry.Id,
                outcomeClass = entry.Payload.OutcomeClass.ToString(),
                extractionHint = entry.Payload.ExtractionHint,
                args = entry.Payload.Args.Select(arg => new
                {
                    name = arg.Name,
                    type = arg.Type.ToString(),
                    required = arg.Required,
                }),
            }),
            positions = request.Positions.Select(position => new
            {
                agentId = position.AgentId,
                control = position.Control.ToString(),
                render = position.RenderText,
            }),
        };

        return "Extract the load-bearing facts of this rendered step:\n"
            + JsonSerializer.Serialize(summary, DramaJson.Options)
            + "\nReturn the facts JSON object only.";
    }

    public static string BuildRepairPrompt(ExtractionRequest request, string previousResponse, IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(errors);

        return "Your previous extraction answer was unusable. Fix every problem and return the complete corrected JSON"
            + " object only.\nProblems:\n- "
            + string.Join("\n- ", errors)
            + "\nPrevious answer:\n"
            + previousResponse
            + "\n\nStep to extract:\n"
            + BuildUserPrompt(request);
    }
}
