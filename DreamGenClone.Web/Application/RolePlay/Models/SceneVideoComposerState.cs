using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay.Models;

/// <summary>
/// The composer's STRUCTURED inputs, stored inside the record's <c>SettingsJson</c> when a composition is staged or
/// started, so a staged composition can be reopened with its shot list, dialogue and on-screen text intact.
///
/// <para>
/// The prompt snapshot alone cannot restore them: it is compiled prose, not the fields that produced it, and parsing
/// shots back out of it would be a guess. Keeping them beside the settings means "Reopen" brings back what the
/// operator actually typed, instead of an empty editor over a prompt they cannot regenerate.
/// </para>
/// </summary>
public sealed class SceneVideoComposerState
{
    public List<SceneVideoShot> Shots { get; set; } = [];

    public List<SceneVideoDialogueLine> Dialogue { get; set; } = [];

    public List<SceneVideoOnScreenText> OnScreenText { get; set; } = [];

    public bool AllowUntrainedLength { get; set; }
}
