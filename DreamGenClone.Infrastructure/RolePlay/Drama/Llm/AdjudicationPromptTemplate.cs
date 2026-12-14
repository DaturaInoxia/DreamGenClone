using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: the adjudication prompt for a prose-originated fact claim.
/// <para>
/// The extraction model reports facts the plan did not decide. That report is an accusation about already-written prose,
/// not an observation: acting on it directly failed steps whose prose was innocent - "ante's a secret this round" is a
/// rule of the game being played, not a character disclosing a secret, and "the moment between them stood there in the
/// lamplight" is atmosphere, not a crossing. This prompt asks one narrow question about the quoted passage, so only a
/// confirmed claim can block a step and a misreading is discarded instead of ending the scene.
/// </para>
/// </summary>
public static class AdjudicationPromptTemplate
{
    public const string SystemPrompt = """
        You judge one claim about a passage of role-play prose that is already written.
        You never rewrite the prose and never comment on its quality.
        Return exactly one JSON object and nothing else: no markdown, no code fences, no commentary.
        The JSON object must have this shape:
        {"establishes": true|false, "reason": "<one short line>"}

        Answer true only when the passage itself shows the named event happening between the named characters.
        Answer false when the passage is a rule of a game, an idiom, a joke, a hypothetical, a memory of an earlier
        scene, a description of atmosphere or mood, or when it otherwise does not show the event itself.

        Some kinds of claim are a COMMITMENT rather than an event that unfolds on the page: a promise, an appointment,
        or an answer to a demand - "ask me at two in the morning", "I'll be right behind you", "not tonight, later".
        You are given the claim's own "definition". When that definition describes a promise, an appointment or an
        answer, answer true when the PASSAGE CONTAINS THE WORDS THAT MAKE THE COMMITMENT. The promised event does not
        have to happen in this passage: a future meeting is made by the offer and the answer, not by the meeting.
        A deferred answer is still an answer. For every other kind of claim, keep the rule above unchanged.
        """;

    public static string BuildUserPrompt(ExtractedFact fact, FactTypeEntry factType, string renderText)
    {
        ArgumentNullException.ThrowIfNull(fact);
        ArgumentNullException.ThrowIfNull(factType);
        ArgumentNullException.ThrowIfNull(renderText);

        return JsonSerializer.Serialize(
            new
            {
                question = "Does the passage show this event happening, so that the prose itself established it?",
                claim = new
                {
                    factTypeId = fact.FactTypeId,
                    subjectAgentId = fact.AgentId,
                    channel = fact.Channel,
                    outcomeClass = factType.Payload.OutcomeClass?.ToString(),
                    definition = factType.Payload.ExtractionHint,
                    // D-135 section 3.3: the claimed garment args are part of the claim. The extractor reported
                    // garment-removed {article: dress} from "she began to take off her earrings"; without the args
                    // the adjudicator could only judge "a removal", and it confirmed the wrong slot.
                    article = fact.Args.TryGetValue("article", out var askedArticle) ? askedArticle : null,
                    garment = fact.Args.TryGetValue("garment", out var askedGarment) ? askedGarment : null,
                },
                passage = fact.EvidenceSpan,
                render = renderText,
            },
            DramaJson.Options);
    }

    /// <summary>
    /// Reads the verdict. An answer that cannot be read returns <c>null</c> so the caller keeps the claim: the guard
    /// against prose deciding outcomes must not quietly weaken because one judgement was unreadable.
    /// </summary>
    public static bool? ParseVerdict(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content[0] != '{')
        {
            return null;
        }

        var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(content));
        if (!JsonDocument.TryParseValue(ref reader, out var document) || document is null)
        {
            return null;
        }

        using (document)
        {
            if (!document.RootElement.TryGetProperty("establishes", out var establishes))
            {
                return null;
            }

            return establishes.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null,
            };
        }
    }
}
