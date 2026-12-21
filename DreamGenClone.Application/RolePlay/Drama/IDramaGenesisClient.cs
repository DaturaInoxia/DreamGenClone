using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>
/// B-170 DATA-MODEL 7 / B-193 8.1 step 6: one <c>DramaGenesis</c> call. <see cref="Draft"/> is the step-1..5 seed the
/// proposal must complete; <see cref="Context"/> carries the allowed sets the proposal may choose from.
/// </summary>
public sealed record DramaGenesisProposalRequest(
    string SessionId,
    string StepId,
    string ScenarioId,
    long SeedValue,
    GenesisSeed Draft,
    GenesisProposalContext Context);

/// <summary>
/// B-170 DATA-MODEL 7: the validated proposal plus the journal-ready transcript of every attempt (the first call and,
/// when needed, the one repair). <see cref="RepairedViolations"/> lists what the repair had to fix.
/// </summary>
public sealed record DramaGenesisProposalResult(
    GenesisProposal Proposal,
    IReadOnlyList<DramaLlmCallRecord> Calls,
    int Attempts,
    IReadOnlyList<string> RepairedViolations);

/// <summary>
/// B-193 8.1 step 6-7: the <c>DramaGenesis</c> role client. It resolves the <c>DramaGenesis</c> Model Manager row
/// (missing row -&gt; <c>DRAMA-CFG-003</c>), calls the model with the genesis prompt, parses the GenesisProposal JSON,
/// validates every id against the allowed sets, and on an invalid proposal re-prompts exactly once with the
/// violations before throwing <c>GEN-009</c>. Implemented by <c>DramaGenesisClient</c> in Infrastructure.
/// </summary>
public interface IDramaGenesisClient
{
    Task<DramaGenesisProposalResult> ProposeAsync(
        DramaGenesisProposalRequest request,
        CancellationToken cancellationToken = default);
}
