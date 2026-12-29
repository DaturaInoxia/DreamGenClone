using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the mid-session session-settings save. The session-settings popup and the creation
/// flow share one settings form; this service persists the operator's verification-profile choice for ONE session only:
/// it rewrites the session header's <c>SettingsJson</c> (the new profile id and an incremented <c>SettingsRevision</c>)
/// and touches nothing else.
/// <para>
/// Saving never invokes a model, never retries or commits a failed draft, and never rewrites committed history or
/// mutates the shared catalog policy: the next explicitly started beat or retry reads the saved revision, and an
/// in-flight beat keeps the settings captured when it began. The profile must name an active catalog entry — a missing
/// or invalid selection fails with a named diagnostic; Strict is never substituted for invalid data.
/// </para>
/// </summary>
public sealed class DramaSessionSettingsService
{
    private readonly IDramaSessionStore _sessions;
    private readonly IDramaCatalogStore _catalog;

    public DramaSessionSettingsService(IDramaSessionStore sessions, IDramaCatalogStore catalog)
    {
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    /// <summary>
    /// Saves <paramref name="verificationProfileId"/> as the session's verification profile and returns the updated
    /// settings. Every save writes a new settings revision, so journal/replay can name the revision each beat ran.
    /// </summary>
    public async Task<SessionSettings> SaveVerificationProfileAsync(
        string sessionId,
        string verificationProfileId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationProfileId);

        var session = await _sessions.GetSessionAsync(sessionId, cancellationToken)
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Session '{sessionId}' has no session header, so its settings cannot be saved.");

        var profileId = verificationProfileId.Trim();
        var entry = await _catalog.GetCurrentAsync(CatalogKinds.VerifierPolicy, profileId, cancellationToken);
        if (entry is null || entry.Status != DramaCatalogStatus.Active)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.VerifierPolicy}', EntryId='{profileId}': the verification profile the session "
                + "settings name is not an active catalog entry; the saved selection fails by name, never as a "
                + "substituted policy.");
        }

        SessionSettings settings;
        try
        {
            settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options)
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{sessionId}' has no valid SessionSettings JSON.");
        }
        catch (JsonException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' has unreadable SettingsJson: {ex.Message}");
        }

        var updated = settings with
        {
            VerificationProfileId = profileId,
            SettingsRevision = settings.SettingsRevision + 1,
        };

        var updatedSession = session with
        {
            SettingsJson = JsonSerializer.Serialize(updated, DramaJson.Options),
            UpdatedUtc = DateTime.UtcNow,
        };

        await _sessions.UpsertSessionAsync(updatedSession, cancellationToken);
        return updated;
    }
}