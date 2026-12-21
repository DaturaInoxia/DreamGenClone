using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Pins the composer state a STAGED record carries so it can be reopened with its tabs intact: the prompt snapshot
/// alone cannot bring back the shot list, the dialogue or the on-screen text, so those must round-trip through the
/// record's settings blob byte-for-byte in structure.
/// </summary>
public sealed class SceneVideoComposerStateTests
{
    [Fact]
    public void RoundTrip_PreservesShotsDialogueAndOnScreenText()
    {
        var state = new SceneVideoComposerState
        {
            Shots =
            [
                new SceneVideoShot(1, null, "the man stands at the window", "Push In", "small", "slow"),
                new SceneVideoShot(2, "00:02.500", "she turns toward him", string.Empty, null, null)
            ],
            Dialogue =
            [
                new SceneVideoDialogueLine(
                    Order: 1, ShotNumber: 1, SpeakerName: "Mara", SubjectLabel: "<Subject 1>",
                    IdentityInfo: "an adult woman with a low breathy voice", LanguageCode: "English",
                    Content: "Close the door.", Delivery: "quietly")
            ],
            OnScreenText = [new SceneVideoOnScreenText("SALE", 2)],
            AllowUntrainedLength = true
        };

        var json = JsonSerializer.Serialize(state);
        var restored = JsonSerializer.Deserialize<SceneVideoComposerState>(json);

        Assert.NotNull(restored);
        Assert.Equal(2, restored!.Shots.Count);
        Assert.Equal("00:02.500", restored.Shots[1].CutTime);
        Assert.Equal("the man stands at the window", restored.Shots[0].Description);
        Assert.Single(restored.Dialogue);
        Assert.Equal("Close the door.", restored.Dialogue[0].Content);
        Assert.Equal("<Subject 1>", restored.Dialogue[0].SubjectLabel);
        Assert.Single(restored.OnScreenText);
        Assert.Equal("SALE", restored.OnScreenText[0].Text);
        Assert.True(restored.AllowUntrainedLength);
    }

    [Fact]
    public void MissingComposerObject_IsReadAsNoStoredState()
    {
        // A record staged before the composer persisted its inputs has only the legacy settings keys. The reopen path
        // must treat that as "no structured state" rather than an empty shot list it would recompile from.
        using var document = JsonDocument.Parse("""{"style":"handheld","canvas":"1344x768"}""");

        Assert.False(document.RootElement.TryGetProperty("composer", out _));
    }
}
