using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;

namespace DreamGenClone.Tests.RolePlay;

public sealed class QwenSceneImageEditPromptCompilerTests
{
    private readonly QwenSceneImageEditPromptCompiler _compiler = new();

    [Fact]
    public void BuildMessages_UsesVersionedSchemaAndPreservesClarificationHistory()
    {
        var messages = _compiler.BuildMessages(new SceneImageEditCompilerContext(
            "Make the foreground woman's shirt red.",
            ["The subject is the woman nearest the window."]));

        Assert.Equal(QwenSceneImageEditPromptCompiler.SchemaVersion, messages.SchemaVersion);
        Assert.Equal(QwenSceneImageEditPromptCompiler.SystemPromptVersion, messages.SystemPromptVersion);
        Assert.Equal(QwenSceneImageEditPromptCompiler.ResponseSchemaName, messages.ResponseSchemaName);
        Assert.Contains("visible locators", messages.SystemMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("woman on image left", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("location-qualified target", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("The user's request is authoritative", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("Never reject a request merely because it changes a category named in the preservation list", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("foreground woman's shirt", messages.UserMessage, StringComparison.Ordinal);
        Assert.Contains("nearest the window", messages.UserMessage, StringComparison.Ordinal);
        Assert.False(messages.ResponseSchema.GetProperty("additionalProperties").GetBoolean());
    }

    /// <summary>
    /// v3: a requested change is the state the image should have AFTER the edit. The compiler must only
    /// verify that the target is visible, never that the requested change is already present, which was
    /// the v2 over-rejection cause for "the man is looking down" / "mid orgasm" intents.
    /// </summary>
    [Fact]
    public void BuildMessages_RequestedChangeIsNeverValidatedAgainstTheSource()
    {
        var messages = _compiler.BuildMessages(new SceneImageEditCompilerContext(
            "change to that the man is looking down, change his facial expression so he looks mid orgasm",
            []));

        Assert.Contains("A requested change describes the state the image should have after the edit", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("never require the requested change itself to be present in the source", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("The source not already showing the requested change is never a reason", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("mid orgasm", messages.SystemMessage, StringComparison.Ordinal);
        Assert.Contains("subjective, emotional, or physiological state", messages.SystemMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("the thing to change is not visible in the source", messages.SystemMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("a visible detail is uncertain", messages.SystemMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMessages_EmptyIntent_Fails()
    {
        Assert.Throws<ArgumentException>(() => _compiler.BuildMessages(new SceneImageEditCompilerContext(" ", [])));
    }

    /// <summary>N5: a region run's compiled prompt carries the confinement clause and the rectangle geometry.</summary>
    [Fact]
    public void BuildMessages_WithARegion_AddsTheConfinementClause()
    {
        var region = new MediaEditRegionOperation(10, 20, 30, 40, GrowMaskBy: 8, FeatherPixels: 24);

        var messages = _compiler.BuildMessages(new SceneImageEditCompilerContext(
            "Change the shirt to red.", [], region));

        Assert.Contains("confined to a rectangular region", messages.UserMessage, StringComparison.Ordinal);
        Assert.Contains("Change only what is inside that rectangle", messages.UserMessage, StringComparison.Ordinal);
        Assert.Contains("from 10% to 40% of the frame's width", messages.UserMessage, StringComparison.Ordinal);
        Assert.Contains("from 20% to 60% of the frame's height", messages.UserMessage, StringComparison.Ordinal);
    }

    /// <summary>N5: a non-region run's compiled prompt carries no confinement clause.</summary>
    [Fact]
    public void BuildMessages_WithoutARegion_HasNoConfinementClause()
    {
        var messages = _compiler.BuildMessages(new SceneImageEditCompilerContext("Change the shirt to red.", []));

        Assert.DoesNotContain("confined to a rectangular region", messages.UserMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("Change only what is inside that rectangle", messages.UserMessage, StringComparison.Ordinal);
    }

    /// <summary>
    /// The region is the APPLICATION's half of the instruction, like preservation: the operator's rectangle is a fact,
    /// so it is appended to the COMPILED PROMPT the operator reads and the revision stores - not left to the vision
    /// model to restate (it appeared only sometimes before, which is why a confined edit could not be told apart from a
    /// whole-frame one).
    /// </summary>
    [Fact]
    public void Parse_WithARegion_AppendsTheConfinementClauseToTheCompiledPrompt()
    {
        var region = new MediaEditRegionOperation(10, 20, 30, 40, GrowMaskBy: 8, FeatherPixels: 24);

        var result = _compiler.Parse(ReadyJson(), region: region);

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        Assert.Contains("confined to a rectangular region", result.CompiledPrompt!, StringComparison.Ordinal);
        Assert.Contains("from 10% to 40% of the frame's width", result.CompiledPrompt!, StringComparison.Ordinal);
        Assert.Contains("from 20% to 60% of the frame's height", result.CompiledPrompt!, StringComparison.Ordinal);
        // The model's own change prose is still the front of the instruction.
        Assert.StartsWith("Change the blue shirt to red", result.CompiledPrompt!, StringComparison.Ordinal);
    }

    /// <summary>The clause is appended once, not twice, when the model already restated the rectangle in its prose.</summary>
    [Fact]
    public void Parse_WithARegion_AppendsTheClauseOnceEvenWhenTheModelMentionedIt()
    {
        var region = new MediaEditRegionOperation(10, 20, 30, 40, GrowMaskBy: 8, FeatherPixels: 24);
        var clause = region.ConfinementClause();

        // A model answer that already carries the exact clause (the compiler's input invited it).
        var json = ReadyWithPromptJson($"Change the blue shirt to red. {clause}");

        var result = _compiler.Parse(json, region: region);

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        Assert.Equal(1, CountOccurrences(result.CompiledPrompt!, clause));
    }

    /// <summary>A whole-frame run's compiled prompt is untouched by the region append.</summary>
    [Fact]
    public void Parse_WithoutARegion_LeavesTheCompiledPromptUnchanged()
    {
        var result = _compiler.Parse(ReadyJson());

        Assert.Equal("Change the blue shirt to red while preserving all other visible details.", result.CompiledPrompt);
    }

    private static int CountOccurrences(string haystack, string needle)
    {
        var count = 0;
        for (var index = haystack.IndexOf(needle, StringComparison.Ordinal); index >= 0;
             index = haystack.IndexOf(needle, index + needle.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    /// <summary>CASE-24: an outpaint run's compiled prompt carries the canvas-extension clause and the geometry.</summary>
    [Fact]
    public void BuildMessages_WithAnOutpaint_AddsTheOutpaintClause()
    {
        var outpaint = new MediaEditOutpaintOperation(MediaEditOutpaintDirection.Right, 50, GrowMaskBy: 2, FeatherPixels: 16);

        var messages = _compiler.BuildMessages(new SceneImageEditCompilerContext(
            "Seamlessly extend the scene.", [], null, outpaint));

        Assert.Contains("extends the canvas outward", messages.UserMessage, StringComparison.Ordinal);
        Assert.Contains("50% toward the right", messages.UserMessage, StringComparison.Ordinal);
        Assert.Contains("empty targets list", messages.UserMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_ReadyResult_ReturnsExecutableGroundedContract()
    {
        var result = _compiler.Parse(ReadyJson());

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        Assert.Single(result.Targets);
        Assert.Equal("foreground-woman", result.Targets[0].Key);
        Assert.Equal("woman in blue shirt at front left", result.Targets[0].VisibleLocator);
        Assert.NotNull(result.Targets[0].Region);
        Assert.Equal("Change the blue shirt to red while preserving all other visible details.", result.CompiledPrompt);
    }

    [Fact]
    public void Parse_ClarificationResult_HasNoExecutablePrompt()
    {
        var result = _compiler.Parse(ResultJson("clarification_required", "Which of the two women should be changed?", null, null));

        Assert.Equal(SceneImageEditCompilationResultStatus.ClarificationRequired, result.Status);
        Assert.Equal("Which of the two women should be changed?", result.ClarificationQuestion);
        Assert.Null(result.CompiledPrompt);
    }

    [Fact]
    public void Parse_InvalidResult_HasNoExecutablePrompt()
    {
        var result = _compiler.Parse(ResultJson("invalid", null, "No visibly standing woman appears in the image.", null));

        Assert.Equal(SceneImageEditCompilationResultStatus.Invalid, result.Status);
        Assert.Equal("No visibly standing woman appears in the image.", result.InvalidReason);
        Assert.Null(result.CompiledPrompt);
    }

    [Theory]
    [InlineData("{not-json")]
    [InlineData("[]")]
    public void Parse_MalformedShape_Fails(string response)
    {
        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(response));
    }

    [Fact]
    public void Parse_ExtraRootField_Fails()
    {
        using var document = JsonDocument.Parse(ReadyJson());
        var root = document.RootElement.EnumerateObject().ToDictionary(item => item.Name, item => item.Value.Clone());
        root["inventedFact"] = JsonSerializer.SerializeToElement("secret relationship");

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(JsonSerializer.Serialize(root)));
    }

    [Fact]
    public void Parse_MissingRequiredRootField_Fails()
    {
        using var document = JsonDocument.Parse(ReadyJson());
        var root = document.RootElement.EnumerateObject()
            .Where(item => item.Name != "preserve")
            .ToDictionary(item => item.Name, item => item.Value.Clone());

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(JsonSerializer.Serialize(root)));
    }

    [Theory]
    [InlineData("unsupported-v2", "ready")]
    [InlineData("scene-image-edit-compiler-v1", "unknown")]
    public void Parse_UnsupportedVersionOrStatus_Fails(string schemaVersion, string status)
    {
        var json = ReadyJson()
            .Replace(QwenSceneImageEditPromptCompiler.SchemaVersion, schemaVersion, StringComparison.Ordinal)
            .Replace("\"status\":\"ready\"", $"\"status\":\"{status}\"", StringComparison.Ordinal);

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(json));
    }

    [Fact]
    public void Parse_ReadyWithoutChangesOrPreserve_Fails()
    {
        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(ResultJson("ready", null, null, "Change it.")));
    }

    /// <summary>
    /// A whole-frame or outpaint edit has no discrete target, so a ready result with an empty targets list is valid
    /// as long as it still names its change, what to keep, and the compiled instruction.
    /// </summary>
    [Fact]
    public void Parse_ReadyWithEmptyTargets_ReturnsReady()
    {
        var json = """
            {
              "schemaVersion":"scene-image-edit-compiler-v1",
              "status":"ready",
              "sourceSummary":"A person lying on a bench in a workshop.",
              "targets":[],
              "requestedChanges":["seamlessly extend the scene"],
              "preserve":["background","lighting","style"],
              "clarificationQuestion":null,
              "invalidReason":null,
              "compiledPrompt":"Seamlessly extend the scene, continuing the background, lighting and style."
            }
            """;

        var result = _compiler.Parse(json);

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        Assert.Empty(result.Targets);
        Assert.Equal("Seamlessly extend the scene, continuing the background, lighting and style.", result.CompiledPrompt);
    }

    [Fact]
    public void Parse_ClarificationWithStrayPrompt_NormalizesToClarification()
    {
        var result = _compiler.Parse(ResultJson("clarification_required", "Which one?", null, "Guess and change one."));

        Assert.Equal(SceneImageEditCompilationResultStatus.ClarificationRequired, result.Status);
        Assert.Equal("Which one?", result.ClarificationQuestion);
        Assert.Null(result.CompiledPrompt);
        Assert.Null(result.InvalidReason);
    }

    [Fact]
    public void Parse_OutOfBoundsRegion_Fails()
    {
        var json = ReadyJson().Replace("\"width\":0.30", "\"width\":0.90", StringComparison.Ordinal);

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(json));
    }

    [Fact]
    public void Parse_DuplicateTargetKey_Fails()
    {
                var json = """
                        {
                            "schemaVersion":"scene-image-edit-compiler-v1",
                            "status":"ready",
                            "sourceSummary":"Two women stand in a living room.",
                            "targets":[
                                {"key":"woman","visibleLocator":"woman at left","region":null},
                                {"key":"woman","visibleLocator":"woman at right","region":null}
                            ],
                            "requestedChanges":["Change the selected shirt to red."],
                            "preserve":["Preserve all other visible details."],
                            "clarificationQuestion":null,
                            "invalidReason":null,
                            "compiledPrompt":"Change the selected shirt to red."
                        }
                        """;

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(json));
    }

    [Fact]
    public void Parse_TargetHeadView_ClassifiesHeadDirection()
    {
        var json = ReadyJson().Replace(
            "\"region\":{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70}",
            "\"region\":{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70},\"headView\":\"profile_left\"",
            StringComparison.Ordinal);

        var result = _compiler.Parse(json);

        Assert.Equal(SceneImageReferenceFaceView.ProfileLeft, result.Targets[0].HeadView);
    }

    [Fact]
    public void Parse_TargetWithoutHeadView_LeavesHeadViewNull()
    {
        var result = _compiler.Parse(ReadyJson());

        Assert.Null(result.Targets[0].HeadView);
    }

    [Fact]
    public void Parse_UnknownHeadViewToken_Fails()
    {
        var json = ReadyJson().Replace(
            "\"region\":{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70}",
            "\"region\":{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70},\"headView\":\"up\"",
            StringComparison.Ordinal);

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(json));
    }

    [Fact]
    public void Parse_InvalidWithEmptyCompiledPromptAndStrayQuestion_NormalizesToInvalid()
    {
        var result = _compiler.Parse(ResultJson("invalid", "Are you sure you want to add pubic hair?", "The request to add pubic hair is not feasible.", ""));

        Assert.Equal(SceneImageEditCompilationResultStatus.Invalid, result.Status);
        Assert.Equal("The request to add pubic hair is not feasible.", result.InvalidReason);
        Assert.Null(result.CompiledPrompt);
        Assert.Null(result.ClarificationQuestion);
    }

    [Fact]
    public void Parse_ClarificationWithEmptyCompiledPrompt_NormalizesToNull()
    {
        var result = _compiler.Parse(ResultJson("clarification_required", "Which visible woman should be edited?", null, ""));

        Assert.Equal(SceneImageEditCompilationResultStatus.ClarificationRequired, result.Status);
        Assert.Equal("Which visible woman should be edited?", result.ClarificationQuestion);
        Assert.Null(result.CompiledPrompt);
        Assert.Null(result.InvalidReason);
    }

    [Fact]
    public void Parse_ReadyWithStrayInvalidReason_NormalizesToReady()
    {
        var json = ReadyJson().Replace("\"invalidReason\":null", "\"invalidReason\":\"Ignore this stray reason.\"", StringComparison.Ordinal);

        var result = _compiler.Parse(json);

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        Assert.NotNull(result.CompiledPrompt);
        Assert.Null(result.InvalidReason);
        Assert.Null(result.ClarificationQuestion);
    }

    [Fact]
    public void Parse_InvalidWithoutReason_StillFails()
    {
        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(ResultJson("invalid", null, null, "")));
    }

    [Fact]
    public void Parse_ClarificationWithoutQuestion_StillFails()
    {
        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(ResultJson("clarification_required", null, null, null)));
    }

    [Fact]
    public void Parse_NonStringCompiledPrompt_StillFails()
    {
        var json = ReadyJson().Replace(
            "\"compiledPrompt\":\"Change the blue shirt to red while preserving all other visible details.\"",
            "\"compiledPrompt\":42",
            StringComparison.Ordinal);

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(json));
    }

    /// <summary>
    /// Measured 2026-10-13 on a scene-image edit: the model returned a field-valid envelope whose compiledPrompt
    /// value was that same envelope serialized as a string. Every field check passed and the JSON was persisted as
    /// the instruction the image editor then executed. The compiled prompt is the only text the editor receives, so
    /// a serialized envelope is refused by name rather than persisted.
    /// </summary>
    [Fact]
    public void Parse_ReadyWhoseCompiledPromptIsTheSerializedEnvelope_Fails()
    {
        var serializedEnvelope = ReadyJson();

        var error = Assert.Throws<InvalidOperationException>(
            () => _compiler.Parse(ReadyWithPromptJson(serializedEnvelope)));

        Assert.Contains("prose instruction", error.Message, StringComparison.Ordinal);
    }

    /// <summary>Any JSON object in the field is refused, not just a copy of the envelope.</summary>
    [Fact]
    public void Parse_ReadyWhoseCompiledPromptIsAJsonObject_Fails()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => _compiler.Parse(ReadyWithPromptJson("{\"instruction\":\"turn the woman to the right\"}")));

        Assert.Contains("prose instruction", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A prose instruction is unaffected by the gate, including one that quotes a phrase.</summary>
    [Fact]
    public void Parse_ReadyWithAProseCompiledPrompt_StillSucceeds()
    {
        var result = _compiler.Parse(ReadyWithPromptJson(
            "Rotate the woman on the image left a full 90 degrees toward the right edge of the image, turning her head, face, shoulders, torso, hips, knees and feet into a clear right-facing side profile; keep her identity, clothing, the basket she carries, and the yard unchanged."));

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        Assert.Contains("side profile", result.CompiledPrompt!, StringComparison.Ordinal);
    }

    /// <summary>Prose that merely opens with a bracket is still an instruction, so it is not refused as JSON.</summary>
    [Fact]
    public void Parse_ReadyWithBracketedProse_StillSucceeds()
    {
        var result = _compiler.Parse(ReadyWithPromptJson(
            "[the woman on the image left] turn her to face the right edge of the image; keep her identity and the room unchanged."));

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
    }

    [Fact]
    public void Parse_PixelScaleRegion_NormalizesUsingSourceDimensions()
    {
        // Real observed output from the local LM Studio backend (llama.cpp grammar does not
        // enforce the schema's 0..1 bounds): pixel coordinates on a 1024x1024 image.
        var json = ReadyJson().Replace(
            "{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70}",
            "{\"x\":690,\"y\":435,\"width\":720,\"height\":180}",
            StringComparison.Ordinal);

        var result = _compiler.Parse(json, 1024, 1024);

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        var region = result.Targets[0].Region!;
        Assert.Equal(690.0 / 1024.0, region.X, 6);
        Assert.Equal(435.0 / 1024.0, region.Y, 6);
        Assert.Equal(1.0 - 690.0 / 1024.0, region.Width, 6); // clamped to stay inside the image
        Assert.Equal(180.0 / 1024.0, region.Height, 6);
        Assert.InRange(region.X + region.Width, 0.999999, 1.000001);
    }

    [Fact]
    public void Parse_PixelScaleRegion_WithoutDimensions_FailsFast()
    {
        var json = ReadyJson().Replace(
            "{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70}",
            "{\"x\":690,\"y\":435,\"width\":720,\"height\":180}",
            StringComparison.Ordinal);

        Assert.Throws<InvalidOperationException>(() => _compiler.Parse(json));
    }

    [Fact]
    public void Parse_PixelScaleRegion_ClampsOverflowIntoImage()
    {
        // Box that overflows the image width in pixels (x=1000, width=200 -> 1200 > 1024).
        var json = ReadyJson().Replace(
            "{\"x\":0.20,\"y\":0.10,\"width\":0.30,\"height\":0.70}",
            "{\"x\":1000,\"y\":100,\"width\":200,\"height\":100}",
            StringComparison.Ordinal);

        var result = _compiler.Parse(json, 1024, 1024);

        Assert.Equal(SceneImageEditCompilationResultStatus.Ready, result.Status);
        var region = result.Targets[0].Region!;
        Assert.InRange(region.X + region.Width, 0.999999, 1.000001);
        Assert.InRange(region.Y + region.Height, 0.0, 1.0);
    }

    private static string ReadyJson() => """
        {
          "schemaVersion":"scene-image-edit-compiler-v1",
          "status":"ready",
          "sourceSummary":"Two women stand in a living room.",
          "targets":[{"key":"foreground-woman","visibleLocator":"woman in blue shirt at front left","region":{"x":0.20,"y":0.10,"width":0.30,"height":0.70}}],
          "requestedChanges":["Change the blue shirt to red."],
          "preserve":["Preserve both women's visible identity, pose, room, lighting, and composition."],
          "clarificationQuestion":null,
          "invalidReason":null,
          "compiledPrompt":"Change the blue shirt to red while preserving all other visible details."
        }
        """;

    private static string ResultJson(string status, string? clarification, string? invalid, string? prompt) => JsonSerializer.Serialize(new
    {
        schemaVersion = QwenSceneImageEditPromptCompiler.SchemaVersion,
        status,
        sourceSummary = "Two women stand in a living room.",
        targets = Array.Empty<object>(),
        requestedChanges = Array.Empty<string>(),
        preserve = Array.Empty<string>(),
        clarificationQuestion = clarification,
        invalidReason = invalid,
        compiledPrompt = prompt
    });

    /// <summary>
    /// A field-valid ready envelope carrying an arbitrary compiled prompt, so a test can drive the
    /// compiled-prompt contract without the changes/preservation checks firing first.
    /// </summary>
    private static string ReadyWithPromptJson(string compiledPrompt) => JsonSerializer.Serialize(new
    {
        schemaVersion = QwenSceneImageEditPromptCompiler.SchemaVersion,
        status = "ready",
        sourceSummary = "A woman walks on a lawn carrying a laundry basket.",
        targets = Array.Empty<object>(),
        requestedChanges = new[] { "Turn her fully to the right." },
        preserve = new[] { "identity", "clothing", "setting" },
        clarificationQuestion = (string?)null,
        invalidReason = (string?)null,
        compiledPrompt
    });
}