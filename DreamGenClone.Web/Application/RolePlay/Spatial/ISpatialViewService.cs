using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using DreamGenClone.Web.Application.RolePlay.Evaluation;

namespace DreamGenClone.Web.Application.RolePlay.Spatial;

/// <summary>
/// The <c>describe_view</c>/<c>describe_path</c> query surface (B-169 FR-3/FR-6) plus the per-actor vantage and the
/// vantage render entry. Facts come from the pure resolver; prose comes from the row (D14).
/// </summary>
public interface ISpatialViewService
{
    Task<SpatialCameraCard?> DescribeViewAsync(
        string locationNodeId,
        string vantageId,
        IReadOnlyList<string>? targetAnchorIds = null,
        CancellationToken cancellationToken = default);

    Task<SpatialPathView?> DescribePathAsync(
        string planId, string pathId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SpatialVantage>> ListVantagesAsync(
        string locationNodeId, CancellationToken cancellationToken = default);

    Task<ActorVantage?> GetActorVantageAsync(
        string sessionId, string characterId, CancellationToken cancellationToken = default);

    Task SetActorVantageAsync(
        string sessionId,
        string characterId,
        string locationNodeId,
        string vantageId,
        string setBy,
        CancellationToken cancellationToken = default);

    Task ClearActorVantageAsync(
        string sessionId, string characterId, CancellationToken cancellationToken = default);

    Task<SceneAssetImage> RenderVantageAsync(
        string locationNodeId,
        string vantageId,
        string modelId,
        string imageSize,
        string? promptCompilerId = null,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="ISpatialViewService" />
public sealed class SpatialViewService : ISpatialViewService
{
    private readonly SpatialRepository _repository;
    private readonly ISceneAssetService? _assets;

    // NFR-2: the plan is loaded once per request scope and cached per Version.
    private readonly Dictionary<string, (int Version, SpatialLayout Layout)> _cache = new(StringComparer.Ordinal);

    public SpatialViewService(SpatialRepository repository, ISceneAssetService? assets = null)
    {
        _repository = repository;
        _assets = assets;
    }

    public async Task<SpatialCameraCard?> DescribeViewAsync(
        string locationNodeId,
        string vantageId,
        IReadOnlyList<string>? targetAnchorIds = null,
        CancellationToken cancellationToken = default)
    {
        var layout = await LoadForNodeAsync(locationNodeId, cancellationToken);
        if (layout is null) return null;

        var vantage = layout.VantageById(vantageId);
        if (vantage is null || !string.Equals(vantage.LocationNodeId, locationNodeId, StringComparison.Ordinal))
        {
            return null;
        }

        return BuildCard(layout, vantage, targetAnchorIds);
    }

    public async Task<SpatialPathView?> DescribePathAsync(
        string planId, string pathId, CancellationToken cancellationToken = default)
    {
        var layout = await LoadLayoutAsync(planId, cancellationToken);
        if (layout is null) return null;

        var path = layout.Paths.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, pathId, StringComparison.Ordinal));
        if (path is null) return null;

        var stops = new List<SpatialPathStopView>();
        foreach (var stop in layout.PathStops
                     .Where(stop => string.Equals(stop.PathId, path.Id, StringComparison.Ordinal))
                     .OrderBy(stop => stop.SortOrder))
        {
            var vantage = layout.VantageById(stop.VantageId);
            var card = vantage is null ? null : BuildCard(layout, vantage, null);
            stops.Add(new SpatialPathStopView(
                stop.SortOrder, stop.VantageId, stop.Notes, card,
                vantage?.ViewContext, vantage?.ImagePrompt));
        }

        return new SpatialPathView(path.Id, path.Name, path.FromZoneId, path.ToNodeId, stops);
    }

    public Task<IReadOnlyList<SpatialVantage>> ListVantagesAsync(
        string locationNodeId, CancellationToken cancellationToken = default)
        => _repository.ListVantagesAsync(locationNodeId, cancellationToken);

    public Task<ActorVantage?> GetActorVantageAsync(
        string sessionId, string characterId, CancellationToken cancellationToken = default)
        => _repository.GetActorVantageAsync(sessionId, characterId, cancellationToken);

    public async Task SetActorVantageAsync(
        string sessionId,
        string characterId,
        string locationNodeId,
        string vantageId,
        string setBy,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) throw new InvalidOperationException("A session id is required.");
        if (string.IsNullOrWhiteSpace(characterId)) throw new InvalidOperationException("A character id is required.");

        var vantage = await _repository.GetVantageAsync(vantageId, cancellationToken)
            ?? throw new InvalidOperationException($"Vantage '{vantageId}' was not found.");
        if (!string.Equals(vantage.LocationNodeId, locationNodeId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Vantage '{vantageId}' belongs to node '{vantage.LocationNodeId}', not '{locationNodeId}'. "
                + "A vantage is node-scoped and is never applied to another room.");
        }

        await _repository.SetActorVantageAsync(new ActorVantage(
            sessionId.Trim(), characterId.Trim(), locationNodeId.Trim(), vantageId.Trim(),
            string.IsNullOrWhiteSpace(setBy) ? "operator" : setBy.Trim(), DateTime.UtcNow), cancellationToken);
    }

    public Task ClearActorVantageAsync(
        string sessionId, string characterId, CancellationToken cancellationToken = default)
        => _repository.ClearActorVantageAsync(sessionId, characterId, cancellationToken);

    public async Task<SceneAssetImage> RenderVantageAsync(
        string locationNodeId,
        string vantageId,
        string modelId,
        string imageSize,
        string? promptCompilerId = null,
        CancellationToken cancellationToken = default)
    {
        var layout = await LoadForNodeAsync(locationNodeId, cancellationToken)
            ?? throw new InvalidOperationException($"Location node '{locationNodeId}' has no spatial plan.");
        var vantage = layout.VantageById(vantageId)
            ?? throw new InvalidOperationException($"Vantage '{vantageId}' is not in plan '{layout.Plan.Id}'.");

        if (string.IsNullOrWhiteSpace(vantage.ImagePrompt))
        {
            throw new InvalidOperationException(
                $"Vantage '{vantage.Name}' has no imagePrompt; there is nothing to render. Author it in the Studio "
                + "first — a vantage without prose is not a silent fallback to the room prompt.");
        }

        // B-169 FR-5/D15: the authored request passes the ONE contract validator, with the geometry rules, BEFORE it is
        // queued. Unlike a generated prompt there is no corrective retry here: the text is the operator's, so the
        // refusal names what they must edit.
        var violations = SceneImagePromptContractValidator
            .ValidateVantageGeometry(vantage.ImagePrompt, vantage, layout)
            .Where(violation => violation.Blocking)
            .ToList();
        if (violations.Count > 0)
        {
            throw new InvalidOperationException(
                $"Vantage '{vantage.Name}' is refused by name and was not rendered:"
                + Environment.NewLine
                + string.Join(Environment.NewLine, violations.Select(violation => "- " + violation.Detail)));
        }

        var assets = _assets
            ?? throw new InvalidOperationException("The vantage render entry requires the scene asset service.");

        var image = await assets.AddGeneratedImageAsync(
            locationNodeId,
            vantage.ImagePrompt,
            modelId,
            imageSize,
            cancellationToken,
            options: new SceneAssetImageGenerationOptions
            {
                // The operator's authored text is both the request and the round-trip input.
                UserInput = vantage.ImagePrompt,
                PromptCompilerId = string.IsNullOrWhiteSpace(promptCompilerId) ? null : promptCompilerId.Trim()
            });

        // The primary SceneAssets.Prompt is untouched (D3): the render is an ordinary named SceneAssetImage.
        return await assets.SetImageDisplayNameAsync(image.Id, vantage.Name, cancellationToken);
    }

    private SpatialCameraCard BuildCard(
        SpatialLayout layout, SpatialVantage vantage, IReadOnlyList<string>? targetAnchorIds)
    {
        var room = layout.RoomByNodeId(vantage.LocationNodeId);
        var validation = SpatialLayoutValidator.Validate(layout, _ => true);
        var warnings = validation.Errors.Concat(validation.Warnings)
            .Where(issue => issue.Message.Contains(vantage.Id, StringComparison.Ordinal))
            .Select(issue => $"[{issue.Code}] {issue.Message}")
            .ToList();

        if (room is null)
        {
            // The site/path vantage is provisional: it has authored prose and no room geometry yet.
            var provisional = new ViewResolution(
                ViewResolutionStatus.Partial,
                $"Vantage '{vantage.Id}' is provisional and has no room geometry; only its authored prose is available.",
                [], [], [], []);
            warnings.Add("[provisional-vantage] no room geometry; the world-level plan is not authored yet.");
            return new SpatialCameraCard(
                vantage.Id, vantage.Name, string.Empty, string.Empty, vantage.Facing,
                vantage.EffectiveHalfAngleDeg, provisional, warnings);
        }

        var resolution = SpatialViewResolver.Resolve(layout, new SpatialViewRequest(
            room.Id, vantage.AnchorId, vantage.Facing, vantage.HalfAngleDeg,
            targetAnchorIds,
            ExpectedInFrameAnchorIds: vantage.InFrameAnchorIds));

        return new SpatialCameraCard(
            vantage.Id, vantage.Name, room.Id, room.Name, vantage.Facing,
            vantage.EffectiveHalfAngleDeg, resolution, warnings);
    }

    private async Task<SpatialLayout?> LoadForNodeAsync(string locationNodeId, CancellationToken cancellationToken)
    {
        var plan = await _repository.GetPlanForNodeAsync(locationNodeId, cancellationToken);
        return plan is null ? null : await LoadLayoutAsync(plan.Id, cancellationToken);
    }

    private async Task<SpatialLayout?> LoadLayoutAsync(string planId, CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(planId, out var cached))
        {
            var current = await _repository.GetPlanAsync(planId, cancellationToken);
            if (current is not null && current.Version == cached.Version)
            {
                return cached.Layout;
            }
        }

        var layout = await _repository.GetLayoutAsync(planId, cancellationToken);
        if (layout is not null)
        {
            _cache[planId] = (layout.Plan.Version, layout);
        }

        return layout;
    }
}
