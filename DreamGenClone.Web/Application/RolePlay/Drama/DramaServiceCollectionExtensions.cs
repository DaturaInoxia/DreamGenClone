using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Web.Application.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Images;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.RolePlay;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// B-170 S2 (B-179): composes the Drama Engine. Registered once from <c>Program.cs</c>; individual services are added
/// here as each S2 task lands. The Drama Engine has no fallbacks and no legacy dependencies (isolation test I-10).
/// </summary>
public static class DramaServiceCollectionExtensions
{
    public static IServiceCollection AddDramaEngine(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Catalog storage (T-S2-10) and its consumers (T-S2-15, T-S2-16).
        services.AddScoped<IDramaCatalogStore, DramaCatalogStore>();
        services.AddScoped<DramaContentPackStateRepository>();
        services.AddScoped<DramaContentSeeder>();
        services.AddScoped<IDramaCatalogResolver, DramaCatalogResolver>();

        // Session, seed, and journal storage (T-S2-11).
        services.AddScoped<IDramaSessionStore, DramaSessionStore>();
        services.AddScoped<IDramaJournalStore, DramaJournalStore>();

        // Genesis (T-S2-26..28).
        services.AddScoped<GenesisCatalogBuilder>();
        services.AddScoped<IDramaGenesisClient, DramaGenesisClient>();
        services.AddScoped<DramaGenesisService>();

        // Step orchestrator, stages 0-12 (T-S2-39); T-S2-41 supplies the compatibility projector.
        services.AddScoped<DramaStepCatalogBuilder>();
        services.AddScoped<DramaReplayer>();
        // D-465: construct the orchestrator explicitly with the finish-move chooser resolved. The chooser is the one
        // isolated finish-selection seam; the finish beat has no tier-draw fallback if this registration is absent.
        services.AddScoped<DramaStepOrchestrator>(services =>
            new DramaStepOrchestrator(
                services.GetRequiredService<IDramaSessionStore>(),
                services.GetRequiredService<IDramaJournalStore>(),
                services.GetRequiredService<DramaReplayer>(),
                services.GetRequiredService<DramaStepCatalogBuilder>(),
                services.GetRequiredService<IDramaCloseClient>(),
                services.GetRequiredService<IDramaExtractionClient>(),
                services.GetRequiredService<RepairLoop>(),
                services.GetRequiredService<IDramaStepProjector>(),
                services.GetRequiredService<IRolePlayDebugEventSink>(),
                finishChooser: services.GetRequiredService<IFinishMoveChooser>()));
        services.AddScoped<IDramaStepProjector, CompatibilityProjector>();
        services.AddScoped<IDramaSessionService, DramaSessionService>();

        // Image-explicitness port (T-S2-42): the Drama implementation reads the committed rung (DATA-MODEL 9.3), and the
        // router in the same folder selects it by RolePlaySession.EngineKind.
        services.AddScoped<LegacySceneImageNarrativeContext>();
        services.AddScoped<DramaSceneImageNarrativeContext>();
        services.AddScoped<ISceneImageNarrativeContext, SceneImageNarrativeContext>();
        // D-135 (2026-11-30): the wardrobe port the scene-image beat analysis reads (Drama folds the journal; legacy
        // reports not-tracked), routed by the session's engine kind.
        services.AddScoped<LegacySceneImageWardrobeContext>();
        services.AddScoped<DramaSceneImageWardrobeContext>();
        services.AddScoped<ISceneImageWardrobeContext, SceneImageWardrobeContext>();

        // Render, close, verifier, and extraction clients (T-S2-36..38) and the render + verify + repair loop (T-S2-37).
        services.AddScoped<IDramaRenderClient, DramaRenderClient>();
        // D-465: the finish-move chooser uses the existing DramaRender model row; this is the one isolated finish-choice seam.
        services.AddScoped<IFinishMoveChooser, DramaFinishMoveChooser>();
        services.AddScoped<IDramaCloseClient, DramaCloseClient>();
        services.AddScoped<IDramaVerifierClient, DramaVerifierClient>();
        services.AddScoped<IDramaExtractionClient, DramaExtractionClient>();
        services.AddScoped<RepairLoop>();

        // Guided editors: the CEL plain-language renderer (T-S2-47) and the six previews (T-S2-48). All are pure
        // services over Domain code; they hold no state of their own.
        services.AddScoped<CelPlainLanguage>();
        services.AddScoped<EligibleNowPreview>();
        services.AddScoped<SelectionSimulatorPreview>();
        services.AddScoped<PropensityPreview>();
        services.AddScoped<HeadlessWhatIfPreview>();
        services.AddScoped<UsedByPreview>();
        services.AddScoped<ResolvedValuePreview>();

        return services;
    }
}
