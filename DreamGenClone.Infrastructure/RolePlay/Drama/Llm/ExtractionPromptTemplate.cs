using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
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
        You extract load-bearing facts from one rendered step of a live drama. You are given the shared scene (the public
        prose every reader saw) and each rendering position's own reader-visible channels.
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
              "evidenceSpan": "<a short verbatim quote from the reader-visible text>"
            }
          ]
        }

        Rules:
        - Always include "facts"; answer {"facts": []} when the step originates no load-bearing fact.
        - Every factTypeId must be one of the listed fact types, and every fact must fill each argument marked
          required, using the declared type: numbers as JSON numbers, everything else as JSON strings.
        - A "loc" argument is a place, not a phrase. Use one of the ids in the step's "locations" list, never a display
          label, a description, or what the prose calls the place. When the prose says "the garden" and the list gives
          id "garden" with label "Garden", write "garden". A place absent from that list is not a place you may name.
          A departure is still a move to one of those places: "left the room" is a move, not an exit from the story.
          Never express a character leaving the story; report no movement rather than invent a destination.
        - A relocation is one fact per WALKER. When the beat moves characters from one place to another - walking out
          together, following someone out, being led out - every character who makes that move gets their own "moved"
          (or "arrived") fact naming the destination in "loc". One person's arrival never carries the others: a pair
          that walks out together is two relocations, not one, and a walker with no fact of their own stays wherever
          the journal last put them.
        - Set plannedCheckId only when the prose realizes that planned check. Use the check's own subject agent for it.
          A planned outcome counts as realized when the shared scene shows it; the positions' interiority is not needed.
        - A planned check is confirmed by a fact whose factTypeId is one of that check's "outcomeFactTypes" when that
          list is non-empty. The checkId is never a fact type. When the list is empty or absent, use a listed fact type
          whose extractionHint matches the resolved clauses, and quote the scene as evidence.
        - The checks list carries "resolvedClauses": what the resolved branch told the writer to render. Those clauses
          describe the realization to look for; they are not evidence by themselves. Confirm a planned outcome only when
          the shared scene actually depicts the act those clauses name, and quote that scene passage in evidenceSpan.
        - A planned outcome is delivered by the shared scene even when the fact's channel is Private or Covert. For a
          planned check, quote the scene; do not confirm it from the plan's decision or the clause text alone.
        - plannedCheckId is null for a fact the prose originated on its own. That is allowed and it is reported, not
          suppressed.
        - "channel" is where the prose states it: Public, Covert, or Private. Never report a covert fact as Public.
        - A prose-originated Public fact must quote the shared scene (or an operator position's own public text). A
          prose-originated Covert or Private fact must quote that position's covert or private text. A position's
          discarded <public> segment is not prose the reader saw and is never evidence.
        - "confidence" is 0..1. "evidenceSpan" is required: the shortest verbatim passage that states the fact.
        - Report one fact per distinct event; do not restate the same fact per position.
        - Blanked passages in the scene are accepted literary replay or participant emotional color, not new events.
          Never recover those passages from a character's private text or use them to confirm a planned check.
          Only newly depicted actions and actual dialogue commitments can earn new state; mood alone cannot.
        - A prologue step lists the aspects its scene must establish. For each one the prose actually establishes, report
          a "prologue-aspect" fact with args {"code": "<the declared aspect code>"}. Never report an aspect the prose does
          not establish; a missing aspect is reported by its absence.
        - Never infer facts from what is missing, from earlier steps, or from your own expectations.
        - Report a fact only when the prose shows it happening between characters. Never report one from a rule of a
          game, an idiom, a joke, a hypothetical, a memory of an earlier scene, or from atmosphere and mood. A line like
          "ante's a secret this round" is a rule, not someone telling a secret.
        - A COMMITMENT is the exception to the rule above: a promise one character makes to another ("I'll be right
          behind you"), an appointment with a time named ("ask me at two in the morning"), or a deferred answer
          ("not now - later"). The words themselves establish it, so report it even though the promised action does not
          happen on this page.
        """;

    public static string BuildUserPrompt(ExtractionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var locations = RequireLocations(request);

        var summary = new
        {
            stepId = request.StepId,
            stepIndex = request.StepIndex,
            clockMinute = request.ClockMinute,
            scene = request.SceneText,
            locations = locations.Select(location => new
            {
                id = location.Id,
                label = location.Label,
            }),
            checks = request.Checks.Select(check => new
            {
                checkId = check.CheckId,
                @class = check.Class.ToString(),
                subjectAgentId = check.SubjectAgentId,
                outcomeId = check.OutcomeId,
                outcomeFactTypes = OutcomeFactTypesFor(request, check.CheckId),
                resolvedClauses = ResolvedClausesFor(request, check.CheckId),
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
            // D-135 section 3.3: what each character is RECORDED wearing before this step. The extractor reports a garment
            // change against this vocabulary; it never decides what is worn.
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
            prologueAspects = request.Aspects is { Count: > 0 }
                ? request.Aspects.Select(aspect => new
                {
                    code = aspect.Code,
                    description = aspect.Description,
                })
                : null,
        };

        var prompt = "Extract the load-bearing facts of this rendered step:\n"
            + JsonSerializer.Serialize(summary, DramaJson.Options);

        prompt += "\nA location argument must be one of the ids in the \"locations\" list above. The label is what the "
            + "prose calls the place; the id is what the state records. Never write a label, a description, or a place "
            + "that is not in the list.";

        // ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-17): prose moves people between the declared places; it
        // never takes a principal out of the story. Off stage is not part of the extraction vocabulary any more - the
        // committer refuses a prose-originated exit for a principal - so the prompt offers no such destination at all.
        prompt += "\nA departure is still a move between places in that list. Never write a destination outside the "
            + "list, and never treat a character leaving the room as leaving the story: if the prose does not say where "
            + "they went, report no movement (or omit a departure's \"loc\") instead of inventing an exit.";

        // D-153 (2026-12-01): the every-walker relocation rule. Measured (session 882f9755, step 5): the prose walked
        // three characters out to the patio and the extraction reported ONE `arrived` (the other man) - the pair's
        // walk-out became a `following` fact with no place, which moves nobody, so the next beat's map still held the
        // pair indoors and every together-gated arc beat was refused. Each walker needs their own move fact.
        prompt += "\nWhen the prose walks more than one character to a new place, report a separate moved or arrived "
            + "fact for EVERY walker, each naming the destination in \"loc\". One arrival does not carry the people who "
            + "walked with them: the state follows each walker, and a walker with no move fact stays where the journal "
            + "last put them.";

        if (request.Aspects is { Count: > 0 })
        {
            prompt += "\nThis step is a PROLOGUE. For each declared prologue aspect the prose actually establishes, "
                + "report a fact with factTypeId \"" + PrologueAspectProgress.FactTypeId
                + "\", args {\"code\":\"<the declared aspect code>\"}, channel \"Public\", and an evidenceSpan quoted "
                + "verbatim from a render. Report no fact for an aspect the prose does not establish. These facts record "
                + "coverage only; they never change the story or decide an outcome.";
        }

        // D-135 section 3.3: the wardrobe channel. The "wardrobe" list is the state of dress BEFORE this step; the fact
        // types garment-worn / garment-adjusted / garment-removed / garment-changed record what the prose showed. The
        // article argument is a slot from the fixed vocabulary, not a free phrase, for the same reason a "loc" argument
        // is an id: "her jeans" and "her denim" must fold to one slot.
        if (request.Wardrobe is { Count: > 0 })
        {
            prompt += "\nThe step's \"wardrobe\" list is what each character is RECORDED wearing before this step. Report "
                + "a garment fact ONLY when the prose shows a change of dress or names a garment as actually on the body: "
                + "garment-worn when a garment is put on (or first worn), garment-adjusted when a worn garment's state "
                + "changes (unbuttoned, open, pulled aside, pushed down), garment-removed when it comes off, "
                + "garment-changed when a slot now holds a different garment (args add \"over\": what it replaced). "
                + "The \"article\" argument MUST be one of the canonical slot names: "
                + string.Join(", ", WardrobeArticles.All)
                + ". Choose the closest slot, never a free phrase. The \"garment\" argument carries the descriptive words "
                + "the prose used (\"his flannel shirt\", \"the black one-piece\"); copy the wardrobe item's assetId into "
                + "\"assetId\" when the prose is clearly the same recorded garment, and omit it otherwise. For every "
                + "garment fact the evidenceSpan MUST name the garment — the article word or the prose's descriptive "
                + "word — and not only a pronoun: a removal quoted as \"drew them down and off\" is grounded by the "
                + "sentence that names the garment (\"her red lace panties … hooked her thumbs in the waistband\"), so "
                + "quote that sentence. When the prose's word differs from the article (\"panties\" for article "
                + "\"underwear\"), set \"garment\" to the prose's word and quote the sentence that names it. \"detail\" "
                + "carries the state of dress in words. The \"agent\" argument is the character the garment is ON (or "
                + "comes off), never the person touching, pulling at, opening or looking at it: \"her hands found the "
                + "front of his shirt\" adjusts HIS shirt - the man's agent id, article shirt - not hers. "
                + "Never report garment-worn for a garment the wardrobe list ALREADY records as worn in that slot: "
                + "restating what the body is wearing is not a change, and the wardrobe entry (with its assetId) is the "
                + "record. Report garment-adjusted only when the state of dress itself changed (opened, pushed aside, "
                + "pulled down), and garment-changed only when the slot now holds a DIFFERENT garment, naming that "
                + "garment and its assetId when the prose is clearly the same recorded item. "
                + "A garment not in the wardrobe list that the prose shows a character WEARING is a new garment the "
                + "actor introduces (swim trunks at the hot tub, a coat from the hall, an outfit the scene puts them in): "
                + "report it as garment-worn with an evidenceSpan that names the garment on the body, even when the "
                + "character is already wearing it as the scene opens and no dressing is shown. Choose the closest "
                + "canonical article slot and put the prose's own word for the garment in the \"garment\" argument. A "
                + "garment merely mentioned, wished for, or remembered is NOT reported as worn. Never move a character "
                + "out of an article the prose does not name: a removal is reported only when the prose shows the "
                + "garment coming off or gone. A garment the prose puts away from the body — bundled under an arm, "
                + "carried in a hand, dropped, or left on a chair — is gone from the body: report it as garment-removed "
                + "for the character it just left, even when the sentence names it in a possessive phrase (\"her blue "
                + "swimsuit bundled under one arm\"). A garment she puts back on after it was off is garment-worn, not "
                + "a removal.";
        }

        // D-039 (2026-11-26): the ONE re-ask after a readable `{"facts": []}` on a beat whose landed outcome owed the
        // page an event. The first answer found nothing; this one is told what the beat decided, so "nothing happened"
        // cannot stand in for "I did not read it". The clause is the contract text the writer was given.
        if (!string.IsNullOrWhiteSpace(request.EmptyRetryClause))
        {
            prompt += "\nYour previous answer for this step was an EMPTY facts array, but this beat's decided outcome "
                + "requires the prose to show something. This is what the beat was told to render: \""
                + request.EmptyRetryClause + "\". Read the renders again and report every load-bearing fact they "
                + "actually show. Report only what the prose shows: if a required argument is not on the page, do not "
                + "invent it, and do not report a fact the prose does not support.";
        }

        return prompt + "\nReturn the facts JSON object only.";
    }

    private static IReadOnlyList<string>? ResolvedClausesFor(ExtractionRequest request, string checkId)
        => request.ResolvedClauses is not null
            && request.ResolvedClauses.TryGetValue(checkId, out var clauses)
            && clauses.Count > 0
                ? clauses
                : null;

    private static IReadOnlyList<string>? OutcomeFactTypesFor(ExtractionRequest request, string checkId)
        => request.OutcomeFactTypes is not null
            && request.OutcomeFactTypes.TryGetValue(checkId, out var factTypes)
            && factTypes.Count > 0
                ? factTypes
                : null;

    /// <summary>
    /// The extraction cannot be asked to address a place without the scenario's vocabulary: an empty list would let the
    /// model invent a place ("the garden" when the id is "garden"), and the failure would arrive later as a silently
    /// refused movement. A missing catalog is a configuration failure naming the field, never a guess.
    /// </summary>
    private static IReadOnlyList<LocationDefinition> RequireLocations(ExtractionRequest request)
    {
        if (request.Locations is null || request.Locations.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Step '{request.StepId}' extraction request has no scenario location vocabulary (ScenarioSetup.locations); "
                + "the extractor cannot address a place without the pinned ids and labels.");
        }

        return request.Locations;
    }

    public static string BuildRepairPrompt(ExtractionRequest request, string previousResponse, IReadOnlyList<string> errors)
    {        ArgumentNullException.ThrowIfNull(request);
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
