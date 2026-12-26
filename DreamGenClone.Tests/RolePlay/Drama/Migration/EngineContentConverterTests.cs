using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

namespace DreamGenClone.Tests.RolePlay.Drama.Migration;

/// <summary>
/// D-568 Step 9B (operator-approved converter edit): the migration converter's engine entry must carry the same
/// authored speech policy as content/drama/EngineSettings/engine.md, including the four facade-voice values, and
/// the generated payload must validate through both validators (raw JSON and typed policy).
/// </summary>
public sealed class EngineContentConverterTests
{
    [Fact]
    public void Engine_SpeechPolicy_MatchesTheAuthoredValues_AndValidatesThroughBothValidators()
    {
        var entry = EngineContentConverter.Convert().Single(candidate =>
            string.Equals(candidate.Kind, CatalogKinds.EngineSettings, StringComparison.Ordinal)
            && string.Equals(candidate.EntryId, "engine", StringComparison.Ordinal));

        // Validator 1: the raw payload JSON passes the pack schema validator.
        var payload = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        var speech = Assert.IsType<SpeechSettings>(payload.Speech);

        // The authored speech policy values, matching engine.md.
        Assert.Equal(30m, speech.ArousalLow);
        Assert.Equal(70m, speech.ArousalHigh);
        Assert.Equal(1, speech.MidClimb);
        Assert.Equal(2, speech.HighClimb);
        Assert.Equal(-1, speech.HesitantPull);
        Assert.Equal(2, speech.FinishClimb);
        Assert.Equal(45m, speech.AdorationArousalFloor);

        // D-568: the four facade-voice values the pack authors.
        Assert.Equal(1, speech.FacadeConversationCeiling);
        Assert.Equal(2, speech.FacadeWhisperCeiling);
        Assert.Equal(2, speech.FacadeWhisperAmount);
        Assert.Equal(2, speech.FacadeNonSpokenIntensity);

        // Validator 2: the typed policy passes the planner's own validation.
        DialoguePlanner.ValidateSettings(speech);
    }
}