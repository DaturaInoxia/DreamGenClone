namespace DreamGenClone.Web.Application.RolePlay.Models;

using DreamGenClone.Web.Application.RolePlay;

public sealed class SceneImageIdentityRequest
{
    public string SessionId { get; set; } = string.Empty;
    public string InteractionId { get; set; } = string.Empty;
    public string ProductionGroupId { get; set; } = string.Empty;
    public string SourceImageId { get; set; } = string.Empty;
    public string Instruction { get; set; } = string.Empty;
    public IReadOnlyList<SceneImageIdentityReferenceSelection>? IdentityReferences { get; set; }
    public IReadOnlyList<ReferenceApplicationSelection>? ReferenceApplications { get; set; }

    /// <summary>
    /// The editor checkpoint this pass runs on. Empty means "the checkpoint that rendered the source attempt", which
    /// is what keeps a correction in the same family as the frame it is correcting (same DiT, same text encoder, same
    /// VAE). Set it to run the same face pass on a DIFFERENT checkpoint on purpose.
    /// </summary>
    public string? EditorModelId { get; set; }
}
