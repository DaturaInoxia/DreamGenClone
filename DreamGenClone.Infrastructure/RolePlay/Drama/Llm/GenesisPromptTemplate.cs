using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-193 8.1 step 6 / B-170 DATA-MODEL 7: the genesis prompt. The system message fixes the GenesisProposal schema and
/// the hard constraints; the user message carries the draft, the open pairs, and every allowed set. The repair message
/// re-states the rejected response plus its violations. Nothing here invents a value: the allowed sets come from the
/// pinned catalog and the session settings.
/// </summary>
public static class GenesisPromptTemplate
{
    public const string SystemPrompt = """
        You are the session genesis planner of a drama role-play engine.
        You propose only the categorical and narrative values that the deterministic genesis draft leaves open.
        Return exactly one JSON object and nothing else: no markdown, no code fences, no commentary.

        The JSON object must have this shape:
        {
          "origins": [ { "a": "<cast agent id>", "b": "<cast agent id>", "originTypeId": "<allowed origin type id>", "rationale": "<one sentence>" } ],
          "backstory": [ { "factTypeId": "<known fact type id>", "args": { "<arg>": "<string or number or boolean>" }, "rationale": "<one sentence>" } ],
          "couples": [ { "a": "<cast agent id>", "b": "<cast agent id>", "type": "<allowed sex-life type>", "rationale": "<one sentence>" } ],
          "arrangement": { "id": "<the session arrangement>", "rationale": "<one sentence>" },
          "climate": "<one paragraph for the review screen>"
        }

        Rules:
        - Always include the origins, backstory, and couples arrays; any of them may be empty, but none may be omitted.
        - Propose exactly one origin for every open pair listed in the user message, and no others.
        - Use only origin type ids from the allowed list. Never invent an agent: every a/b must be in the cast.
        - couples may be empty; when provided, use only the allowed sex-life types for that couple.
        - arrangement is optional; when provided, its id must equal the allowed arrangement.
        - backstory may be empty; every factTypeId must be in the genesis-proposable fact type list. It carries no truth
          flag. Propose only a character's history (how a man comes across, what the marriage has been like, what she has
          wanted): never an engine record (theme windows, ignitions, lovers-before, group/activity/betrayal records) and
          never an event of the night itself (a notice, a suspicion, a lie, an arrival).
        - Every item needs a short rationale. climate is required.
        - Do not sample numbers, do not restate the draft's numeric values, do not mention hard limits.
        """;

    public static string BuildUserPrompt(DramaGenesisProposalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var summary = new
        {
            sessionId = request.SessionId,
            scenarioId = request.ScenarioId,
            seedValue = request.SeedValue,
            seedMode = request.Draft.Mode.ToString(),
            cast = request.Draft.Agents.Select(a => new
            {
                agentId = a.AgentId,
                role = a.Role,
                principal = a.Principal,
                personalityPreset = a.PresetRefs.Personality,
                sexualSelfPreset = a.PresetRefs.SexualSelf,
                desires = a.Desires,
                fantasies = a.Fantasies,
            }),
            couples = request.Draft.Couples.Select(c => new
            {
                a = c.A,
                b = c.B,
                sampledType = c.Type,
                marriagePreset = c.MarriagePresetRef,
            }),
            openPairs = request.Context.OpenPairs.Select(p => new { a = p.A, b = p.B }),
            allowedOrigins = request.Context.AllowedOriginTypeIds,
            allowedCoupleTypes = request.Context.Couples.Select(c => new
            {
                a = c.A,
                b = c.B,
                types = c.AllowedTypes,
            }),
            allowedArrangement = request.Context.AllowedArrangements,
            // GENESIS-PROPOSABLE (2026-11-24): the model is offered ONLY the fact types flagged genesisProposable. The
            // catalog's engine bookkeeping and in-scene events are not in this list, so a compliant proposal cannot name
            // them (and the assembler drops one with GEN-W04 if a model names one anyway).
            genesisProposableFactTypes = request.Context.ProposableFactTypeIds,
        };

        return "Complete this genesis draft. The scenario, cast, open pairs, and allowed sets are:\n"
            + JsonSerializer.Serialize(summary, DramaJson.Options)
            + "\nReturn the GenesisProposal JSON object only.";
    }

    public static string BuildRepairPrompt(
        DramaGenesisProposalRequest request,
        string previousResponse,
        IReadOnlyList<string> violations)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(violations);

        return "Your previous genesis proposal was rejected. Fix every violation and return the complete corrected"
            + " JSON object only.\nViolations:\n- "
            + string.Join("\n- ", violations)
            + "\nPrevious response:\n"
            + previousResponse
            + "\n\nDraft and allowed sets:\n"
            + BuildUserPrompt(request);
    }
}
