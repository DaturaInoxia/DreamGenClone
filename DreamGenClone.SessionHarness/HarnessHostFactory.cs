using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.Processing;
using DreamGenClone.Infrastructure.Models;
using DreamGenClone.SessionHarness.Recording;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.ModelManager;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.SessionHarness;

/// <summary>
/// Hosts the web app's service container in-process. Isolated-copy runs suppress media jobs; live runs retain the
/// production registrations.
/// </summary>
internal sealed class HarnessHostFactory : WebApplicationFactory<global::Program>
{
    internal static readonly string[] MediaJobTypes =
    [
        "scene-image-beat-generation",
        "scene-image-prompt-generation",
        "scene-image-rendering",
        "scene-image-editing",
        "scene-image-edit-prompt-compilation",
        "scene-image-edit-description",
        "scene-asset-image-edit-prompt-compilation",
        "scene-asset-image-edit-description",
        "scene-asset-image-editing",
        "media-edit-prompt-compilation",
        "media-edit-description",
        "media-edit-image-editing",
        "scene-asset-generation",
        "scene-video-rendering",
        "wardrobe-item-prompt-generation",
        "produced-image-generation",
        "scene-asset-editing",
        "scene-asset-profile-pack-generation",
        "location-image-analysis",
        "SceneBeatCatalogue",
        "SceneBeatProductionPlan",
        "SceneMomentDiscovery",
        "SceneMomentEnrichment",
    ];

    private readonly HarnessRunPaths _paths;
    private readonly string _workingConnectionString;
    private readonly bool _live;
    private readonly ResolvedModelRoles _roles = new();
    private readonly CallLog _callLog = new();

    internal HarnessHostFactory(HarnessRunPaths paths, string? liveDatabasePath = null)
    {
        _paths = paths;
        _live = liveDatabasePath is not null;
        _workingConnectionString = _live
            ? new SqliteConnectionStringBuilder
            {
                DataSource = liveDatabasePath,
                Mode = SqliteOpenMode.ReadWrite,
            }.ToString()
            : $"Data Source={Path.Combine(paths.WorkingDir, "session.db")}";
        Directory.CreateDirectory(paths.WorkingDir);
        Directory.CreateDirectory(paths.LogsDir);
        Directory.CreateDirectory(paths.MediaDir);
    }

    internal SuppressedJobLog SuppressedJobs { get; } = new();

    internal IReadOnlyList<RecordedCall> Calls => _callLog.Snapshot();

    internal string WorkingConnectionString => _workingConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var repoRoot = HarnessRunPaths.FindRepositoryRoot();
        var contentRoot = Path.Combine(repoRoot, "DreamGenClone.Web");

        builder.UseEnvironment("Development");
        builder.UseContentRoot(contentRoot);

        builder.ConfigureAppConfiguration((_, config) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Persistence:ConnectionString"] = _workingConnectionString,
            };
            if (!_live)
            {
                settings["Persistence:SceneImageRoot"] = Path.Combine(_paths.MediaDir, "scene-images");
                settings["Persistence:SceneVideoRoot"] = Path.Combine(_paths.MediaDir, "scene-videos");
                settings["Serilog:WriteTo:1:Args:path"] = Path.Combine(_paths.LogsDir, "dreamgenclone-harness-.log");
            }

            config.AddInMemoryCollection(settings);
        });

        builder.ConfigureTestServices(services =>
        {
            if (_live)
            {
                return;
            }

            // The scene-asset startup recovery mutates the working copy at startup; the harness does not recover media.
            var recovery = services.FirstOrDefault(d =>
                d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(SceneAssetPendingJobRecovery));
            if (recovery is not null)
            {
                services.Remove(recovery);
            }

            // Generic queue: keep the 4 RP semantic handlers; suppress every media handler.
            services.RemoveAll<IBackgroundJobHandler>();
            services.AddScoped<IBackgroundJobHandler, SemanticInteractionAnalysisJobHandler>();
            services.AddScoped<IBackgroundJobHandler, EncounterSummaryJobHandler>();
            services.AddScoped<IBackgroundJobHandler, LocationDetectionJobHandler>();
            services.AddScoped<IBackgroundJobHandler, SteerGenerationJobHandler>();
            foreach (var type in MediaJobTypes)
            {
                var jobType = type;
                services.AddScoped<IBackgroundJobHandler>(_ => new HarnessSuppressedJobHandler(jobType, SuppressedJobs));
            }

            // Durable lane: every durable handler is media; suppress them all (the lane stays wired).
            services.RemoveAll<IDurableBackgroundJobHandler>();
            foreach (var type in MediaJobTypes)
            {
                var jobType = type;
                services.AddScoped<IDurableBackgroundJobHandler>(_ => new HarnessSuppressedJobHandler(jobType, SuppressedJobs));
            }

            RegisterRecording(services);
        });
    }

    private void RegisterRecording(IServiceCollection services)
    {
        // ICompletionClient (singleton) -> recording decorator over the real client.
        services.RemoveAll<ICompletionClient>();
        services.AddSingleton<CompletionClient>();
        services.AddSingleton<ICompletionClient>(sp =>
            new RecordingCompletionClient(sp.GetRequiredService<CompletionClient>(), _roles, _callLog));

        // IModelResolutionService (scoped) -> recording decorator that tags ResolvedModel with its AppFunction.
        // The concrete ModelResolutionService stays resolvable so IMultimodalModelResolutionService still casts to it.
        services.RemoveAll<IModelResolutionService>();
        services.RemoveAll<IMultimodalModelResolutionService>();
        services.AddScoped<ModelResolutionService>();
        services.AddScoped<IModelResolutionService>(sp =>
            new RecordingModelResolutionService(sp.GetRequiredService<ModelResolutionService>(), _roles));
        services.AddScoped<IMultimodalModelResolutionService>(sp =>
            sp.GetRequiredService<ModelResolutionService>());
    }

    internal void VerifyWorkingConnectionString()
    {
        using var scope = Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DreamGenClone.Infrastructure.Configuration.PersistenceOptions>>().Value;
        if (!string.Equals(options.ConnectionString, _workingConnectionString, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"The harness host resolved connection string '{options.ConnectionString}' instead of '{_workingConnectionString}'.");
        }
    }
}
