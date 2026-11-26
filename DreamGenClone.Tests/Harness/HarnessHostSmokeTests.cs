using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.SessionHarness;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.Tests.Harness;

public sealed class HarnessHostSmokeTests : IAsyncLifetime
{
    private HarnessHostFactory? _factory;
    private string? _runDir;

    public Task InitializeAsync()
    {
        _runDir = Path.Combine(Path.GetTempPath(), $"harness-smoke-{Guid.NewGuid():N}");
        var paths = HarnessRunPaths.Create(HarnessRunPaths.FindRepositoryRoot(), "smoke", _runDir);
        _factory = new HarnessHostFactory(paths);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_runDir is not null)
        {
            try
            {
                Directory.Delete(_runDir, recursive: true);
            }
            catch
            {
                // Temp cleanup is best-effort.
            }
        }
    }

    [Fact]
    public void Host_Starts_AndResolvesRpServices()
    {
        Assert.NotNull(_factory);
        using var scope = _factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IRolePlayEngineService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IRolePlayAutoCompleteService>());
    }

    [Fact]
    public void MediaHandlers_AreSuppressed_AndSemanticHandlersAreReal()
    {
        Assert.NotNull(_factory);
        using var scope = _factory.Services.CreateScope();
        var handlers = scope.ServiceProvider.GetRequiredService<IEnumerable<IBackgroundJobHandler>>().ToList();

        Assert.IsType<HarnessSuppressedJobHandler>(handlers.Single(h => h.JobType == "scene-image-rendering"));
        Assert.IsType<SemanticInteractionAnalysisJobHandler>(
            handlers.Single(h => h.JobType == BackgroundJobTypes.SemanticInteractionAnalysis));
    }

    [Fact]
    public void ConnectionString_IsTheWorkingCopy()
    {
        Assert.NotNull(_factory);
        _factory.VerifyWorkingConnectionString();
    }

    /// <summary>
    /// <c>drama-create</c> composes the web container (DramaCreateRunner.CreateLive) and drives its real
    /// <see cref="IDramaSessionService"/>; the transcript projection on that path must be the real
    /// <c>CompatibilityProjector</c>, never a no-op bypass. The orchestrator awaits it at stage 11.
    /// </summary>
    [Fact]
    public void DramaCreatePath_ResolvesTheRealProjector()
    {
        Assert.NotNull(_factory);
        using var scope = _factory.Services.CreateScope();

        Assert.IsType<CompatibilityProjector>(scope.ServiceProvider.GetRequiredService<IDramaStepProjector>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDramaSessionService>());
    }
}
