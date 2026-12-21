using DreamGenClone.Domain.ModelManager;

namespace DreamGenClone.Web.Application.ModelManager;

/// <summary>
/// The editor checkpoints a face-only identity pass may run on, and which one THIS pass should start on.
///
/// A source-image checkpoint and its editor are two rows by design (the generation row is kept out of the editor
/// pickers), so "use the checkpoint that rendered this image" is a question only a catalogue can answer: it pairs the
/// two rows by the diffusion artifact both of them name. The list is not "every editor model" — an identity pass
/// carries a face as a REFERENCE IMAGE, so a model that cannot carry references (the 2511/Rapid-AIO editors declare no
/// identity strategy at all) is not an option, and a camera-angle LoRA is not a face pass.
/// </summary>
public interface IIdentityEditModelCatalog
{
    /// <summary>
    /// The identity-capable editor checkpoints, with the one that rendered <paramref name="sourceModelId"/> ranked
    /// first, plus the selection this pass should start on. Never throws for a missing or unpaired source: an
    /// unpaired source yields no rank and no default, and the caller then keeps the configured editor default.
    /// </summary>
    Task<IdentityEditModelCatalogResult> DescribeAsync(
        string? sourceModelId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The editor model a face-only identity pass must run on: <paramref name="requestedModelId"/> when the operator
    /// changed the selection, otherwise the checkpoint that rendered the source, otherwise the configured editor
    /// default. A requested model that is not an identity-capable editor is refused here, by name, before any row is
    /// written or any render is paid for.
    /// </summary>
    Task<ResolvedImageEditorModel> ResolveAsync(
        string? requestedModelId,
        string? sourceModelId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// <see cref="Choices"/> ordered for the picker (the source's own checkpoint first), <see cref="DefaultModelId"/> the
/// selection the pass should start on, and the two display names the surface needs to SAY why that is the default
/// instead of leaving the operator to guess.
/// </summary>
public sealed record IdentityEditModelCatalogResult(
    IReadOnlyList<SceneImageModelChoice> Choices,
    string? DefaultModelId,
    string? DefaultModelName,
    string? SourceModelId,
    string? SourceModelName)
{
    /// <summary>No identity-capable editor row is configured at all.</summary>
    public static readonly IdentityEditModelCatalogResult Empty = new([], null, null, null, null);

    /// <summary>The default came from pairing the source image's checkpoint with its editor row.</summary>
    public bool DefaultIsTheSourceCheckpoint
        => !string.IsNullOrWhiteSpace(DefaultModelId)
           && !string.IsNullOrWhiteSpace(SourceModelId)
           && !string.IsNullOrWhiteSpace(SourceModelName);
}
