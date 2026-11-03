using DreamGenClone.Domain.RolePlay.Spatial;
using DreamGenClone.Infrastructure.RolePlay.Spatial;

namespace DreamGenClone.Web.Application.RolePlay.Spatial;

/// <summary>
/// The authoring surface over persisted spatial rows (B-169 FR-7 / D18): the sheet is the bulk-seed format, this service
/// is the runtime editor, and the Domain validator is the one decision path both call.
/// </summary>
public interface ISpatialLayoutService
{
    Task<SpatialLayout?> GetLayoutForNodeAsync(string locationNodeId, CancellationToken cancellationToken = default);

    Task<SpatialLayout?> GetLayoutAsync(string planId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SpatialVantage>> ListVantagesAsync(string locationNodeId, CancellationToken cancellationToken = default);

    Task<SpatialVantage?> GetVantageAsync(string vantageId, CancellationToken cancellationToken = default);

    Task<SpatialVantage> SaveVantageAsync(SpatialVantage vantage, CancellationToken cancellationToken = default);

    Task DeleteVantageAsync(string vantageId, CancellationToken cancellationToken = default);

    Task SetPrimaryVantageAsync(string vantageId, CancellationToken cancellationToken = default);

    Task<SpatialLayoutValidationResult> ValidateAsync(SpatialLayout layout, CancellationToken cancellationToken = default);

    Task<SpatialLayoutValidationResult> ValidateSheetAsync(string sheetJson, CancellationToken cancellationToken = default);

    Task<SpatialLayout> ImportSheetAsync(string sheetJson, CancellationToken cancellationToken = default);

    Task<string> ExportSheetAsync(string planId, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="ISpatialLayoutService" />
public sealed class SpatialLayoutService : ISpatialLayoutService
{
    private readonly SpatialRepository _repository;
    private readonly ISceneAssetService _assets;

    public SpatialLayoutService(SpatialRepository repository, ISceneAssetService assets)
    {
        _repository = repository;
        _assets = assets;
    }

    public Task<SpatialLayout?> GetLayoutForNodeAsync(string locationNodeId, CancellationToken cancellationToken = default)
        => _repository.GetLayoutForNodeAsync(locationNodeId, cancellationToken);

    public Task<SpatialLayout?> GetLayoutAsync(string planId, CancellationToken cancellationToken = default)
        => _repository.GetLayoutAsync(planId, cancellationToken);

    public Task<IReadOnlyList<SpatialVantage>> ListVantagesAsync(
        string locationNodeId, CancellationToken cancellationToken = default)
        => _repository.ListVantagesAsync(locationNodeId, cancellationToken);

    public Task<SpatialVantage?> GetVantageAsync(string vantageId, CancellationToken cancellationToken = default)
        => _repository.GetVantageAsync(vantageId, cancellationToken);

    public async Task<SpatialVantage> SaveVantageAsync(
        SpatialVantage vantage, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(vantage);
        if (string.IsNullOrWhiteSpace(vantage.Name))
            throw new InvalidOperationException("A vantage name is required.");
        if (string.IsNullOrWhiteSpace(vantage.AnchorId))
            throw new InvalidOperationException($"Vantage '{vantage.Name}' has no camera anchor.");
        if (string.IsNullOrWhiteSpace(vantage.LocationNodeId))
            throw new InvalidOperationException($"Vantage '{vantage.Name}' has no location node.");

        var layout = await _repository.GetLayoutForNodeAsync(vantage.LocationNodeId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Vantage '{vantage.Name}' cannot be saved: node '{vantage.LocationNodeId}' has no spatial plan.");

        var anchor = layout.AnchorById(vantage.AnchorId)
            ?? throw new InvalidOperationException(
                $"Vantage '{vantage.Name}' names camera anchor '{vantage.AnchorId}', which is not in plan '{layout.Plan.Id}'.");
        if (!string.Equals(anchor.OwnerNodeId, vantage.LocationNodeId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Vantage '{vantage.Name}' is attached to node '{vantage.LocationNodeId}', but its camera anchor "
                + $"'{anchor.Id}' is owned by node '{anchor.OwnerNodeId}'.");
        }

        // UpsertVantageAsync clears every other primary for the node in the same transaction; calling
        // SetVantagePrimaryAsync first would throw for a brand-new vantage id.
        var saved = await _repository.UpsertVantageAsync(vantage, cancellationToken);
        return saved;
    }

    public Task DeleteVantageAsync(string vantageId, CancellationToken cancellationToken = default)
        => _repository.DeleteVantageAsync(vantageId, cancellationToken);

    public Task SetPrimaryVantageAsync(string vantageId, CancellationToken cancellationToken = default)
        => _repository.SetVantagePrimaryAsync(vantageId, true, cancellationToken);

    public async Task<SpatialLayoutValidationResult> ValidateAsync(
        SpatialLayout layout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var existing = await _repository.GetLayoutAsync(layout.Plan.Id, cancellationToken);
        var nodeIds = await KnownNodeIdsAsync(cancellationToken);
        return SpatialLayoutValidator.Validate(layout, nodeIds.Contains, existing);
    }

    public async Task<SpatialLayoutValidationResult> ValidateSheetAsync(
        string sheetJson, CancellationToken cancellationToken = default)
    {
        var parsed = SpatialLayoutSheet.Parse(sheetJson);
        if (!parsed.Succeeded || parsed.Layout is null)
        {
            return new SpatialLayoutValidationResult(
                parsed.Errors.Select(error => new SpatialLayoutIssue("sheet", error)).ToList(),
                [],
                []);
        }

        return await ValidateAsync(parsed.Layout, cancellationToken);
    }

    public async Task<SpatialLayout> ImportSheetAsync(
        string sheetJson, CancellationToken cancellationToken = default)
    {
        var parsed = SpatialLayoutSheet.Parse(sheetJson);
        if (!parsed.Succeeded || parsed.Layout is null)
        {
            throw new InvalidOperationException(
                "The layout sheet cannot be imported: " + string.Join("; ", parsed.Errors));
        }

        var validation = await ValidateAsync(parsed.Layout, cancellationToken);
        if (!validation.IsValid)
        {
            throw new InvalidOperationException(
                "The layout sheet cannot be imported until its named errors are fixed:" + Environment.NewLine
                + validation.Describe());
        }

        await _repository.ImportLayoutAsync(parsed.Layout, overwriteProse: false, cancellationToken);
        return (await _repository.GetLayoutAsync(parsed.Layout.Plan.Id, cancellationToken))!;
    }

    public async Task<string> ExportSheetAsync(string planId, CancellationToken cancellationToken = default)
    {
        var layout = await _repository.GetLayoutAsync(planId, cancellationToken)
            ?? throw new InvalidOperationException($"Spatial plan '{planId}' was not found.");
        return SpatialLayoutSheet.Serialize(layout);
    }

    private async Task<HashSet<string>> KnownNodeIdsAsync(CancellationToken cancellationToken)
    {
        var assets = await _assets.ListAssetsAsync(cancellationToken);
        return assets.Select(asset => asset.Id).ToHashSet(StringComparer.Ordinal);
    }
}
