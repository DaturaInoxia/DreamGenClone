using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// One extraction position: the rendered agent, who controls it (an operator-supplied position's facts carry
/// <see cref="FactProvenance.Operator"/> provenance, ARCHITECTURE-V2 A-29), and its reader-visible text.
/// <para>
/// ARCHITECTURE-V2 12.1a: an engine position's <c>&lt;public&gt;</c> is discarded at commit, so it is not evidence and is
/// not passed to the extractor. <see cref="RenderText"/> is what the reader can see from this position (its covert and
/// private channels; an operator's own text is public and included). <see cref="PublicText"/> is the position's own
/// public text only when it is actually reader-visible (an operator position, or a step whose scene did not parse);
/// <see cref="CovertPrivateText"/> is the position's covert and private text, used to ground its own covert/private facts.
/// </para>
/// </summary>
public sealed record ExtractionPosition(
    string AgentId,
    string DisplayName,
    AgentControl Control,
    string RenderText,
    string PublicText,
    string CovertPrivateText);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14: one batched synchronous load-bearing extraction over every channel of a step,
/// with the <c>StepPlan</c> context — the resolved checks an extraction can confirm and the pinned load-bearing fact
/// types it may report.
/// <para>
/// <see cref="SceneText"/> is the step's shared scene: the only public prose the reader saw. It is part of the request
/// because a planned outcome delivered by the scene (and not by any position's interiority) must be confirmable, and
/// because a Public fact may only be grounded there.
/// </para>
/// <para>
/// <see cref="Aspects"/> is non-empty only for a prologue beat: the scenario's declared aspects, which the extraction is
/// told to report (as <c>prologue-aspect</c> facts) when the prose established them. Ordinary steps pass none.
/// </para>
/// <para>
/// <see cref="ResolvedClauses"/> maps a planned check id to the contract clauses the resolved branch asked the writer to
/// render. They describe what realization looks like; they are not evidence and cannot confirm an outcome on their own.
/// The extractor still has to find the act depicted in the shared scene.
/// </para>
/// <para>
/// <see cref="Locations"/> is the scenario's pinned location vocabulary (id + label), from
/// <see cref="ScenarioSetup.Locations"/>. A <c>loc</c> argument must be one of those ids; the prompt carries the list so
/// the model can address a place the state knows instead of writing a prose phrase "the garden" that no id matches.
/// A request without the vocabulary fails by name rather than letting the model guess (ARCHITECTURE-V2 section 16.1
/// rule 4).
/// </para>
/// <para>
/// <see cref="Cast"/> is every agent in the session, id and display name, including the ones this step gave no rendering
/// position to. It exists so an agent argument the prose names by display name resolves to an id even when that character
/// is only present in the room: session <c>840bd051</c> step 17 threw <c>DRAMA-CEL-003 agent 'Ken' does not exist</c>
/// because a <c>ladder.1a</c> beat staged for Becky and Dean was narrated with Ken watching it.
/// </para>
/// <para>
/// <see cref="EstablishedDetails"/> is the committed state's own textual record — the evidence spans of the facts already
/// in state. The observation guard reads it to answer "is this physical detail already canon?" before a Perception fact
/// can make an incidental injury into state (2026-11-20; see <c>ObservationGrounding</c>). A condition that no earlier
/// fact names is new even if a character mentioned it in passing.
/// </para>
/// </summary>
public sealed record ExtractionRequest(
    string SessionId,
    string StepId,
    int StepIndex,
    int ClockMinute,
    IReadOnlyList<ExtractionPosition> Positions,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<PrologueAspect>? Aspects = null,
    string SceneText = "",
    IReadOnlyDictionary<string, IReadOnlyList<string>>? ResolvedClauses = null,
    IReadOnlyList<LocationDefinition>? Locations = null,
    IReadOnlyList<ExtractionPosition>? Cast = null,
    IReadOnlyList<string>? EstablishedDetails = null,
    /// <summary>
    /// D-039 (2026-11-26): the clause the beat's landed outcome owed, set ONLY on the one re-ask after a READABLE answer
    /// that carried no facts (`{"facts": []}`) on a beat the page owed an event. The first ask carries null; the re-ask
    /// names the clause so the model is told what it was supposed to have found. It is not a repair of an unreadable
    /// answer (that is <see cref="ExtractionCallResult.Unusable"/>) and it never reaches the state: if the second answer
    /// is empty too, the step commits with a named <c>extractionEmpty</c> deviation.
    /// </summary>
    string? EmptyRetryClause = null,
    /// <summary>
    /// D-135 section 3.3: the garment state each character is recorded wearing as the step's prose was written, folded
    /// from the committed facts. The extractor reads it as the canonical article vocabulary — a garment the prose puts on
    /// is reported as <c>garment-worn</c> against one of these articles, a change of dress as <c>garment-adjusted</c>, and
    /// a garment the state does not have may only be added with dressing evidence. Empty/null means no garment state is
    /// recorded (a documented absence; the extractor then reports what the prose shows without a comparison).
    /// </summary>
    IReadOnlyList<WornGarment>? Wardrobe = null,
    /// <summary>
    /// The fact types the resolved branch of each planned check writes, keyed by check id (see
    /// <c>CheckOutcomeFacts.ForPlan</c>). The extraction prompt names them so the model confirms a check with a listed
    /// fact type — the check id is never a fact type. Null on a caller that has no storylet; the prompt then states the
    /// fallback rule only.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>>? OutcomeFactTypes = null,
    IReadOnlyList<string>? ExcludedScenePassages = null);

/// <summary>
/// B-170 DATA-MODEL 8 / SLICE-S2 section 3: the extracted load-bearing facts plus the journal-ready call records,
/// including the one repair re-prompt when the model's response was unusable. <see cref="Discarded"/> carries every
/// per-fact claim the parser or the prose adjudication refused, with its reason, so the step can journal a discard
/// instead of failing over one malformed claim.
/// <para>
/// <see cref="Unusable"/> is set when the answer stayed unreadable after its one repair. The client then returns silence
/// (no facts) instead of failing the step (ARCHITECTURE-V2 section 14, amended 2026-11-10): the step commits, any planned
/// <c>lands</c> outcome is withheld exactly as an unconfirmed one, and this record is journaled so the operator can see
/// that the miss was an unreadable model answer. A malformed REQUEST or an infrastructure fault is never folded into
/// this record: those still throw and still stop the step.
/// </para>
/// </summary>
public sealed record ExtractionCallResult(
    IReadOnlyList<ExtractedFact> Facts,
    IReadOnlyList<DramaLlmCallRecord> Calls,
    int Attempts,
    IReadOnlyList<ExtractionDiscard> Discarded,
    ExtractionUnusable? Unusable = null);

/// <summary>
/// B-170 ARCHITECTURE-V2 section 14 / SLICE-S2 section 3: the <c>DramaExtraction</c> role client. It resolves the
/// <c>DramaExtraction</c> Model Manager row (a missing row is <c>DRAMA-CFG-003</c>), makes one batched call, validates
/// every fact against the pinned catalog and the plan, and returns the journal-ready records. An unusable response is
/// re-asked exactly once; a response that is still unusable is <c>DRAMA-EXT-001</c> (the step cannot reconcile).
/// Implemented by <c>DramaExtractionClient</c> in Infrastructure.
/// </summary>
public interface IDramaExtractionClient
{
    Task<ExtractionCallResult> ExtractAsync(ExtractionRequest request, CancellationToken cancellationToken = default);
}
