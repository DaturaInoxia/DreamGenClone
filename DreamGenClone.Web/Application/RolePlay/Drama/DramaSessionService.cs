using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// B-170 S2: the Drama session service facade. Genesis (T-S2-26..28) lives in <see cref="DramaGenesisService"/>, the
/// step pipeline (T-S2-39) in <see cref="DramaStepOrchestrator"/>, and mid-session cast introduction (D-527 Slice 6C)
/// in <see cref="DramaCastAdmissionService"/>; this type composes them behind the single
/// <see cref="IDramaSessionService"/> port so callers (the workspace, the harness, and the first-run test) see one
/// session service.
/// </summary>
public sealed class DramaSessionService : IDramaSessionService
{
    private readonly DramaGenesisService _genesis;
    private readonly DramaStepOrchestrator _steps;
    private readonly DramaCastAdmissionService? _castAdmission;
    private readonly DramaSessionSettingsService? _settings;

    public DramaSessionService(DramaGenesisService genesis, DramaStepOrchestrator steps)
    {
        _genesis = genesis ?? throw new ArgumentNullException(nameof(genesis));
        _steps = steps ?? throw new ArgumentNullException(nameof(steps));
        _castAdmission = null;
    }

    [ActivatorUtilitiesConstructor]
    public DramaSessionService(
        DramaGenesisService genesis,
        DramaStepOrchestrator steps,
        DramaCastAdmissionService castAdmission,
        DramaSessionSettingsService? settings = null)
    {
        _genesis = genesis ?? throw new ArgumentNullException(nameof(genesis));
        _steps = steps ?? throw new ArgumentNullException(nameof(steps));
        _castAdmission = castAdmission ?? throw new ArgumentNullException(nameof(castAdmission));
        _settings = settings;
    }

    public Task<GenesisSeed> RepinAsync(string sessionId, CancellationToken cancellationToken = default)
        => _genesis.RepinAsync(sessionId, cancellationToken);

    public Task<GenesisSeed> CreateGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default)
        => _genesis.CreateGenesisDraftAsync(sessionId, cancellationToken);

    public Task<GenesisSeed?> GetGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default)
        => _genesis.GetGenesisDraftAsync(sessionId, cancellationToken);

    public Task<GenesisSeed> EditGenesisDraftAsync(
        string sessionId,
        GenesisSeed seed,
        CancellationToken cancellationToken = default)
        => _genesis.EditGenesisDraftAsync(sessionId, seed, cancellationToken);

    public Task<GenesisSeed> AcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default)
        => _genesis.AcceptGenesisAsync(sessionId, cancellationToken);

    public Task<GenesisSeed> AutoAcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default)
        => _genesis.AutoAcceptGenesisAsync(sessionId, cancellationToken);

    public Task<GenesisSeed> PinGenesisAsync(
        string sourceSessionId,
        string newSessionId,
        long seedValue,
        CancellationToken cancellationToken = default)
        => _genesis.PinGenesisAsync(sourceSessionId, newSessionId, seedValue, cancellationToken);

    public Task<DramaStepResult> PlayStepAsync(
        string sessionId,
        DramaGranularity? granularity = null,
        CancellationToken cancellationToken = default)
        => _steps.PlayStepAsync(DramaStepRequest.Continue(sessionId, granularity, agentDirected: true), cancellationToken);

    public Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default)
        // D-175: the app's auto-play also runs the director/manager (the step request must set AgentDirected).
        => _steps.PlayToEndAsync(sessionId, agentDirected: true, cancellationToken);

    public Task<DramaStepResult> EndSessionAsync(string sessionId, CancellationToken cancellationToken = default)
        => _steps.EndSessionAsync(sessionId, cancellationToken);

    public Task<DramaSessionRecord> ResumeAsync(string sessionId, CancellationToken cancellationToken = default)
        => _steps.ResumeAsync(sessionId, cancellationToken);

    public Task<DramaStepResult> RetryProseAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default)
        => _steps.RetryProseAsync(sessionId, stepIndex, cancellationToken);

    public Task<DramaStepResult> RetryStepAsync(
        string sessionId,
        int stepIndex,
        CancellationToken cancellationToken = default)
        => _steps.RetryStepAsync(sessionId, stepIndex, cancellationToken);

    public Task<DramaCastAdmissionOptions> LoadCastAdmissionOptionsAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
        => RequireCastAdmission().LoadCastAdmissionOptionsAsync(sessionId, cancellationToken);

    public Task<DramaCastAdmissionResult> AdmitOtherManAsync(
        DramaCastAdmissionRequest request,
        CancellationToken cancellationToken = default)
        => RequireCastAdmission().AdmitOtherManAsync(request, cancellationToken);

    public Task<SessionSettings> SaveVerificationProfileAsync(
        string sessionId,
        string verificationProfileId,
        CancellationToken cancellationToken = default)
        => RequireSettings().SaveVerificationProfileAsync(sessionId, verificationProfileId, cancellationToken);

    private DramaCastAdmissionService RequireCastAdmission()
    {
        if (_castAdmission is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "DramaCastAdmissionService is not configured on this DramaSessionService instance.");
        }

        return _castAdmission;
    }

    private DramaSessionSettingsService RequireSettings()
    {
        if (_settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "DramaSessionSettingsService is not configured on this DramaSessionService instance.");
        }

        return _settings;
    }
}
