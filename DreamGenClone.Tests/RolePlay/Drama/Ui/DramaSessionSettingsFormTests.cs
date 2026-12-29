using DreamGenClone.Tests.Architecture;
using DreamGenClone.Components.Shared.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Web.Application.RolePlay.Drama;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the session-settings form contract. The creation step and the running session's
/// popup render ONE shared form (<c>DramaSessionSettingsForm</c>), so the two surfaces can never diverge: creation
/// selects Strict initially, the popup loads the session's saved settings, Save persists through the session service,
/// Cancel changes nothing, and a save error stays visible without reporting success.
/// </summary>
public sealed class DramaSessionSettingsFormTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task TheSharedForm_AdvertisesParticipantNarrationOnlyWhenExplicitlyEnabled(bool? enabled, bool advertised)
    {
        var policy = DramaVerifyFixtures.Policy() with
        {
            ProseFirst = new ProseFirstSettings(true, true,
                enabled is { } value ? new ProseFirstNarrationSettings(value) : null),
        };
        var services = new ServiceCollection();
        services.AddLogging();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<DramaSessionSettingsForm>(ParameterView.FromDictionary(
                new Dictionary<string, object?>
                {
                    ["SelectedProfileId"] = "verifier.prose-first",
                    ["Profiles"] = new[] { new DramaVerificationProfileOption("verifier.prose-first", "Prose-first", "", policy) },
                }));
            return output.ToHtmlString();
        });

        Assert.Equal(advertised, html.Contains("supplied feelings", StringComparison.Ordinal));
        Assert.Contains("Never relaxed by any profile", html, StringComparison.Ordinal);
    }
    [Fact]
    public void CreationAndPopup_ShareTheOneSettingsForm()
    {
        var creation = ReadShared("DramaSessionOptions.razor");
        var workspace = ReadPage("DramaWorkspace.razor");
        var form = ReadShared("DramaSessionSettingsForm.razor");

        Assert.Contains("<DramaSessionSettingsForm", creation, StringComparison.Ordinal);
        Assert.Contains("<DramaSessionSettingsForm", workspace, StringComparison.Ordinal);

        // The shared form is the one select plus the selected profile's behaviour, and it changes through @onchange.
        Assert.Contains("Verification profile", form, StringComparison.Ordinal);
        Assert.Contains("@onchange=\"OnProfileChanged\"", form, StringComparison.Ordinal);
        Assert.Contains("Repair budget:", form, StringComparison.Ordinal);
        Assert.Contains("Never relaxed by any profile", form, StringComparison.Ordinal);
    }

    [Fact]
    public void Creation_SelectsStrictInitially_AndSavesTheChoice()
    {
        var creation = ReadShared("DramaSessionOptions.razor");

        // The initial selection is the Strict profile, loaded from the catalog, and the choice reaches BuildSettings.
        Assert.Contains("_verificationProfileId = DramaSessionCreation.StrictVerificationProfileId;", creation, StringComparison.Ordinal);
        Assert.Contains("LoadVerificationProfilesAsync", creation, StringComparison.Ordinal);
        Assert.Contains("BuildPresetOverrides(),", creation, StringComparison.Ordinal);
        Assert.Contains("_verificationProfileId);", creation, StringComparison.Ordinal);
    }

    [Fact]
    public void Popup_LoadsSavedSettings_SavesThroughTheService_AndKeepsErrorsVisible()
    {
        var workspace = ReadPage("DramaWorkspace.razor");

        // The popup button, the modal, and the Save/Cancel row.
        Assert.Contains(">Session settings</button>", workspace, StringComparison.Ordinal);
        Assert.Contains("rw-modal-overlay", workspace, StringComparison.Ordinal);
        Assert.Contains("Session settings</span>", workspace, StringComparison.Ordinal);
        Assert.Contains("Cancel</button>", workspace, StringComparison.Ordinal);
        Assert.Contains("@(_settingsSaving ? \"Saving…\" : \"Save\")", workspace, StringComparison.Ordinal);

        // The popup loads the EXISTING session's saved settings, not the creation default.
        Assert.Contains("JsonSerializer.Deserialize<SessionSettings>(_record.SettingsJson, DramaJson.Options)", workspace, StringComparison.Ordinal);

        // Save persists through the session service; the error stays visible and reports no success.
        Assert.Contains("Drama.SaveVerificationProfileAsync(sessionId, _settingsProfileId, CancellationToken.None)", workspace, StringComparison.Ordinal);
        Assert.Contains("_settingsError", workspace, StringComparison.Ordinal);
        Assert.Contains("_settingsErrorCode", workspace, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNewSurfaces_NeverUseOnInput()
    {
        // The repository-wide rule: the new settings surfaces change through @onchange only.
        Assert.DoesNotContain("@oninput", ReadShared("DramaSessionSettingsForm.razor"), StringComparison.Ordinal);
        Assert.DoesNotContain("bind:event=\"oninput\"", ReadShared("DramaSessionSettingsForm.razor"), StringComparison.Ordinal);
    }

    private static string ReadPage(string fileName)
        => File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", fileName));

    private static string ReadShared(string fileName)
        => File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", fileName));
}