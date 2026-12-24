using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.Architecture;

public sealed class FallbackScannerTests
{
    private static bool HasHit(string source, string rule)
        => FallbackScanner.Scan("Test.cs", source).Any(h => h.Rule == rule);

    // F1: '??' not followed by 'throw'.
    [Theory]
    [InlineData("var x = y ?? 1;", true)]
    [InlineData("return a ?? b;", true)]
    [InlineData("x = y ?? default;", true)]
    [InlineData("var x = y ?? throw new InvalidOperationException();", false)]
    [InlineData("var x = \"a ?? b\";", false)]
    [InlineData("// x ?? 1", false)]
    public void F1_CoalescingNotFollowedByThrow(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F1"));

    [Fact]
    public void F1_EncounterFrameInvalidValueDiagnosticCoalesces_AreClassifiedAsNonFallbacks()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Director/EncounterFrame.cs";
        const string source = """
            _ => throw InvalidValue(fact.FactId, Args.Encounter,
                rawEncounter.ToString() ?? "(null)", "a durable encounter id or legacy encounter number"),
            throw InvalidValue(factId, Args.RouteDestinationId, frame.RouteDestinationId ?? "(absent)",
                "a destination paired with routeCompletedAtStep");
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, source), hit => hit.Rule == "F1");
    }

    [Fact]
    public void F1_EncounterFrameDiagnosticClassification_DoesNotHideOtherOrNestedCoalesces()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Director/EncounterFrame.cs";
        const string source = """
            _ => throw InvalidValue(fact.FactId, Args.Encounter,
                rawEncounter.ToString() ?? "(null)", "different diagnostic"),
            var route = frame.RouteDestinationId ?? configuredDestination;
            var nested = frame.RouteDestinationId ?? (configuredDestination ?? currentLocation);
            """;

        var hits = FallbackScanner.Scan(path, source).Where(hit => hit.Rule == "F1").ToList();

        Assert.Collection(hits,
            hit => Assert.Equal(2, hit.Line),
            hit => Assert.Equal(3, hit.Line),
            hit => Assert.Equal(4, hit.Line),
            hit => Assert.Equal(4, hit.Line));
        Assert.Equal(2, FallbackScanner.Scan(
                "Domain/RolePlay/Drama/Director/EncounterFrame.cs",
                """
                _ => throw InvalidValue(fact.FactId, Args.Encounter,
                    rawEncounter.ToString() ?? "(null)", "a durable encounter id or legacy encounter number"),
                throw InvalidValue(factId, Args.RouteDestinationId, frame.RouteDestinationId ?? "(absent)",
                    "a destination paired with routeCompletedAtStep");
                """)
            .Count(hit => hit.Rule == "F1"));
    }

    [Fact]
    public void F1_DramaPromptBuilderBudgetDiagnosticCoalesce_IsClassifiedAsNonFallback()
    {
        const string path = "DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs";
        const string source = """
            if (body.Length > budget)
            {
                var name = diagnosticName ?? configName;
                throw new DramaConfigurationException(
                    "DRAMA-BUD-001",
                    $"prompt section '{name}' is {body.Length} characters, over its budget of {budget} characters"
                    + $" (EngineSettings.sectionBudgets.{configName}); shorten the content or raise the configured budget.");
            }
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, source), hit => hit.Rule == "F1");
    }

    [Fact]
    public void F1_DramaPromptBuilderDiagnosticClassification_DoesNotHideAlteredOrBehavioralContexts()
    {
        const string path = "DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs";
        const string diagnostic = """
            if (body.Length > budget)
            {
                var name = diagnosticName ?? configName;
                throw new DramaConfigurationException(
                    "DRAMA-BUD-001",
                    $"prompt section '{name}' is {body.Length} characters, over its budget of {budget} characters"
                    + $" (EngineSettings.sectionBudgets.{configName}); shorten the content or raise the configured budget.");
            }
            """;
        const string changedExceptionCode = """
            if (body.Length > budget)
            {
                var name = diagnosticName ?? configName;
                throw new DramaConfigurationException(
                    "DRAMA-BUD-002",
                    $"prompt section '{name}' is {body.Length} characters, over its budget of {budget} characters"
                    + $" (EngineSettings.sectionBudgets.{configName}); shorten the content or raise the configured budget.");
            }
            """;
        const string behaviorContext = """
            var selectedName = diagnosticName ?? configName;
            sections.Add(new PromptSection(section, selectedName, body, budget));
            """;
        const string adjacentFallback = diagnostic + "\nvar selectedName = diagnosticName ?? configName;";

        Assert.Equal(1, FallbackScanner.Scan(path, changedExceptionCode).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, behaviorContext).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, adjacentFallback).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(
                "DreamGenClone.Web/Application/RolePlay/Drama/Prompts/Other.cs",
                diagnostic)
            .Count(hit => hit.Rule == "F1"));
    }

    [Fact]
    public void F1_ExceptionTextDiagnosticCoalesces_AreClassifiedOnlyInExactContexts()
    {
        const string payloadValidatorPath = "DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs";
        const string payloadValidator = """
            private static DramaConfigurationException MissingTimeframeMemory(string entryId, string? field)
            {
                var fieldName = field ?? "historyWindow.memory";
                return new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.TimeframeProfile}', EntryId='{entryId}', Field='{fieldName}': is required "
                    + "(fullRecentBeats, excerptOlderBeats, excerptSentences, excerptMaxChars); a timeframe without writer-memory "
                    + "tier settings is not valid and has no code default.");
            }
            """;
        const string orchestratorPath = "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs";
        const string finishChooser = """
            if (result.MoveKey is null || result.Error is { Length: > 0 })
            {
                throw new DramaConfigurationException(
                    "DRAMA-FINISH-001",
                    $"The finish-move chooser returned no usable move for '{storylet.Id}' at step '{journal.StepId}': "
                    + (result.Error ?? "no move key"));
            }
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(payloadValidatorPath, payloadValidator), hit => hit.Rule == "F1");
        Assert.DoesNotContain(FallbackScanner.Scan(orchestratorPath, finishChooser), hit => hit.Rule == "F1");
    }

    [Fact]
    public void F1_ExceptionTextDiagnosticClassification_DoesNotHideChangedOrBehavioralContexts()
    {
        const string payloadValidatorPath = "DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs";
        const string payloadValidator = """
            private static DramaConfigurationException MissingTimeframeMemory(string entryId, string? field)
            {
                var fieldName = field ?? "historyWindow.memory";
                return new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.TimeframeProfile}', EntryId='{entryId}', Field='{fieldName}': is required "
                    + "(fullRecentBeats, excerptOlderBeats, excerptSentences, excerptMaxChars); a timeframe without writer-memory "
                    + "tier settings is not valid and has no code default.");
            }
            """;
        const string orchestratorPath = "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs";
        const string finishChooser = """
            if (result.MoveKey is null || result.Error is { Length: > 0 })
            {
                throw new DramaConfigurationException(
                    "DRAMA-FINISH-001",
                    $"The finish-move chooser returned no usable move for '{storylet.Id}' at step '{journal.StepId}': "
                    + (result.Error ?? "no move key"));
            }
            """;

        Assert.Equal(1, FallbackScanner.Scan(
                payloadValidatorPath,
                payloadValidator.Replace("\"DRAMA-CFG-002\"", "\"DRAMA-CFG-003\"", StringComparison.Ordinal))
            .Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(
                orchestratorPath,
                finishChooser.Replace("\"DRAMA-FINISH-001\"", "\"DRAMA-FINISH-002\"", StringComparison.Ordinal))
            .Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(
                payloadValidatorPath,
                payloadValidator + "\nvar selectedField = field ?? \"historyWindow.memory\";")
            .Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(
                orchestratorPath,
                finishChooser + "\nvar selectedError = result.Error ?? \"no move key\";")
            .Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(
                "DreamGenClone.Domain/RolePlay/Drama/Catalog/Other.cs",
                payloadValidator)
            .Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(
                "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/Other.cs",
                finishChooser)
            .Count(hit => hit.Rule == "F1"));
    }

    [Fact]
    public void F1_ActStagingExposureDiagnostic_ExemptsOnlyTheExactCall()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs";
        const string diagnostic = "var reading = ActExposure.For(storylet, entryId ?? \"(act)\");";

        Assert.DoesNotContain(FallbackScanner.Scan(path, diagnostic), hit => hit.Rule == "F1");
        Assert.DoesNotContain(FallbackScanner.Scan(path.Replace('/', '\\'), diagnostic), hit => hit.Rule == "F1");
        Assert.Equal(1, FallbackScanner.Scan(path, "var id = entryId ?? \"(act)\";").Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, "var reading = ActExposure.For(storylet, entryId ?? configuredId);").Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, "var reading = Other.For(storylet, entryId ?? \"(act)\");").Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, diagnostic + " Use(reading);").Count(hit => hit.Rule == "F1"));
        Assert.Equal(2, FallbackScanner.Scan(path, diagnostic + " var id = entryId ?? configuredId;").Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, diagnostic + "\nvar positionId = entryId ?? configuredId;").Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", diagnostic).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan("Other/RolePlay/Drama/Director/ActStaging.cs", diagnostic).Count(hit => hit.Rule == "F1"));
    }

    [Fact]
    public void F1_DisplayWitnessRecordedMode_ExemptsOnlyTheResolvedDecisionLabel()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Director/DisplayWitness.cs";
        const string decision = """
            return new DisplayWitnessDecision(
                husband.AgentId,
                wifeId,
                otherId,
                storylet.Id,
                mode ?? "auto",
                propensity,
                perception,
                knowledge,
                response,
                drive,
                reading,
                risk.Risk,
                risk.ThrillBonus,
                control,
                clauses.MustInclude,
                clauses.MustNot,
                effects,
                draw);
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, decision), hit => hit.Rule == "F1");
        Assert.DoesNotContain(FallbackScanner.Scan(path.Replace('/', '\\'), decision), hit => hit.Rule == "F1");
        Assert.Equal(1, FallbackScanner.Scan(path, "var chosen = mode ?? \"auto\";").Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, decision.Replace("propensity,", "configuredPropensity,", StringComparison.Ordinal)).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, decision.Replace("\"auto\"", "\"default\"", StringComparison.Ordinal)).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", decision).Count(hit => hit.Rule == "F1"));
        Assert.Equal(1, FallbackScanner.Scan(path, decision + "\nvar choice = mode ?? configuredMode;").Count(hit => hit.Rule == "F1"));
        Assert.Equal(2, FallbackScanner.Scan(path, decision.Replace("mode ?? \"auto\",", "mode ?? (configuredMode ?? \"auto\"),", StringComparison.Ordinal)).Count(hit => hit.Rule == "F1"));
    }

    // F2: '??='.
    [Theory]
    [InlineData("x ??= 1;", true)]
    [InlineData("_field ??= default;", true)]
    [InlineData("a.b ??= c;", true)]
    [InlineData("x ?? throw new InvalidOperationException();", false)]
    [InlineData("var x = \"a ??= b\";", false)]
    [InlineData("x = a ?? b;", false)]
    public void F2_CoalescingAssignment(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F2"));

    // F3: GetValueOrDefault(.
    [Theory]
    [InlineData("x.GetValueOrDefault();", true)]
    [InlineData("x.GetValueOrDefault(5);", true)]
    [InlineData("a.b.GetValueOrDefault(0m);", true)]
    [InlineData("x.Value;", false)]
    [InlineData("var s = \"GetValueOrDefault(\";", false)]
    [InlineData("GetValueOrDefaultSomething();", false)]
    public void F3_GetValueOrDefaultCall(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F3"));

    // F4: a catch block whose body contains no throw.
    [Theory]
    [InlineData("try { } catch { log(); }", true)]
    [InlineData("try { } catch (Exception ex) { log(ex); }", true)]
    [InlineData("try { } catch { }", true)]
    [InlineData("try { } catch (Exception) { throw; }", false)]
    [InlineData("try { } catch { throw new InvalidOperationException(); }", false)]
    [InlineData("try { } catch { log(); throw; }", false)]
    public void F4_CatchBlockWithoutThrow(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F4"));

    [Fact]
    public void F4_MultiLineCatchWithoutThrow_IsDetected()
    {
        const string source = "try\n{\n    work();\n}\ncatch (Exception ex)\n{\n    log(ex);\n}\n";
        Assert.True(HasHit(source, "F4"));
    }

    // F5: Math.Max/Min/Clamp with a numeric literal argument.
    [Theory]
    [InlineData("Math.Max(0, x);", true)]
    [InlineData("Math.Min(12, y);", true)]
    [InlineData("Math.Clamp(v, 0, 100);", true)]
    [InlineData("Math.Max(a, b);", false)]
    [InlineData("Math.Min(x, y);", false)]
    [InlineData("Math.Clamp(v, lo, hi);", false)]
    public void F5_MathClampWithNumericLiteral(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F5"));

    [Theory]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);", false)]
    [InlineData("DreamGenClone.Domain\\RolePlay\\Drama\\Director\\StoryletSelector.cs", "var from = Math.Max( 0 , request.Recent.Count - RecentRepeatWindow ); // index", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = readerText.LastIndexOf(\"\\n\\n\", Math.Max(at - 1, 0), StringComparison.Ordinal);", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);", true)]
    [InlineData("Other/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/Extraction/GarmentClaimGrounding.cs", "var start = Math.Max(at - 1, 0);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/Other.cs", "var start = Math.Max(at - 1, 0);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - configuredWindow);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow + configured);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Other.Math.Max(0, request.Recent.Count - RecentRepeatWindow);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var limit = Math.Max(0, request.Recent.Count - RecentRepeatWindow);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow) + configured;", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var limit = Math.Max(at - 1, 0);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = readerText.LastIndexOf(\"x\", Math.Max(at - 1, 0), StringComparison.Ordinal);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = readerText.LastIndexOf(\"\\n\\n\", Math.Max(at - 1, 0), StringComparison.OrdinalIgnoreCase);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var limit = readerText.LastIndexOf(\"\\n\\n\", Math.Max(at - 1, 0), StringComparison.Ordinal);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = Math.Max(at - configured, 0);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = Math.Max(at - 1, 1);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = Math.Min(at - 1, 0);", true)]
    public void F5_IndexBounds_ExemptOnlyTheProvenCalls(string path, string source, bool expected)
    {
        var hits = FallbackScanner.Scan(path, source);
        Assert.Equal(expected, hits.Any(hit => hit.Rule == "F5"));
    }

    [Theory]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);")]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs", "var start = readerText.LastIndexOf(\"\\n\\n\", Math.Max(at - 1, 0), StringComparison.Ordinal);")]
    public void F5_IndexBounds_DoNotHideAdjacentConfigurationClamps(string path, string indexBound)
    {
        var source = indexBound + " var limit = Math.Max(0, configuredLimit);\n"
            + "var cap = Math.Clamp(configuredCap, 0, 100);\n"
            + "var fallback = configured ? configuredLimit : 0;";

        var hits = FallbackScanner.Scan(path, source);

        Assert.Collection(hits,
            hit => { Assert.Equal("F5", hit.Rule); Assert.Equal(1, hit.Line); },
            hit => { Assert.Equal("F5", hit.Rule); Assert.Equal(2, hit.Line); },
            hit => { Assert.Equal("F6", hit.Rule); Assert.Equal(3, hit.Line); });
    }

    // F6: a conditional expression whose false branch is a numeric literal.
    [Theory]
    [InlineData("x ? y : 50.0;", true)]
    [InlineData("x ? y : 12)", true)]
    [InlineData("var z = a ? b : 0;", true)]
    [InlineData("Foo(count: 12);", false)]
    [InlineData("x ? y : z;", false)]
    [InlineData("int? n = 5;", false)]
    public void F6_ConditionalWithNumericFalseBranch(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F6"));

    [Theory]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterAxes.cs", "+ (participants.HusbandRole == EncounterHusbandRole.Participant ? 1 : 0);", false)]
    [InlineData("Domain/RolePlay/Drama/Director/Other.cs", "+ (participants.HusbandRole == EncounterHusbandRole.Participant ? 1 : 0);", true)]
    [InlineData("Domain/RolePlay/Legacy/Director/EncounterAxes.cs", "+ (participants.HusbandRole == EncounterHusbandRole.Participant ? 1 : 0);", true)]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterAxes.cs", "+ (participants.HusbandRole == EncounterHusbandRole.Participant ? configured : 0);", true)]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterAxes.cs", "+ (participants.HusbandRole == EncounterHusbandRole.Outsider ? 1 : 0);", true)]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterAxes.cs", "var limit = configured ? configuredLimit : 0;", true)]
    [InlineData("Domain/RolePlay/Drama/Director/EncounterAxes.cs", "+ (participants.HusbandRole == EncounterHusbandRole.Participant ? 1 : 0); var limit = configured ? configuredLimit : 0;", true)]
    public void F6_EncounterParticipantCount_ExemptsOnlyTheProvenCount(string path, string source, bool expected)
    {
        var hits = FallbackScanner.Scan(path, source);
        Assert.Equal(expected, hits.Any(hit => hit.Rule == "F6"));
    }

    [Theory]
    [InlineData("Web/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0),", false)]
    [InlineData("Web\\RolePlay\\Drama\\Orchestration\\DramaStepOrchestrator.cs", "sceneNumber : sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0), // increment", false)]
    [InlineData("Web/RolePlay/Drama/Orchestration/Other.cs", "sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0),", true)]
    [InlineData("Web/RolePlay/Legacy/Orchestration/DramaStepOrchestrator.cs", "sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0),", true)]
    [InlineData("Web/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? configuredIncrement : 0),", true)]
    [InlineData("Web/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 0 : 1),", true)]
    [InlineData("Web/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "sceneNumber: sceneBrief.SceneNumber + (sceneBrief.IsConfigured ? 1 : 0),", true)]
    [InlineData("Web/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "budget: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0),", true)]
    public void F6_SceneOpenCounter_ExemptsOnlyTheProvenCount(string path, string source, bool expected)
    {
        var hits = FallbackScanner.Scan(path, source);
        Assert.Equal(expected, hits.Any(hit => hit.Rule == "F6"));
    }

    [Fact]
    public void SceneOpenCounter_DoesNotHideNearbyFallbackOrClamp()
    {
        const string path = "Web/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs";
        const string source = """
            sceneNumber: sceneBrief.SceneNumber + (sceneBrief.SceneOpens ? 1 : 0),
            budget: configured ? configuredBudget : 0,
            limit: Math.Max(0, configuredLimit),
            """;

        var hits = FallbackScanner.Scan(path, source);

        Assert.Collection(hits,
            hit => { Assert.Equal("F6", hit.Rule); Assert.Equal(2, hit.Line); },
            hit => { Assert.Equal("F5", hit.Rule); Assert.Equal(3, hit.Line); });
    }

    [Theory]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "var needed = 2 + excerpt.Length + (omittedWouldMarker ? 2 + OmittedMemoryMarker.Length : 0);", false)]
    [InlineData("DreamGenClone.Web\\Application\\RolePlay\\Drama\\Prompts\\DramaPromptBuilder.cs", "var needed = 2 + excerpt.Length + (omittedWouldMarker ? 2 + OmittedMemoryMarker.Length : 0); // marker", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "return end + 1 < text.Length ? end + 1 : -1;", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/Other.cs", "var needed = 2 + excerpt.Length + (omittedWouldMarker ? 2 + OmittedMemoryMarker.Length : 0);", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Legacy/Prompts/DramaPromptBuilder.cs", "return end + 1 < text.Length ? end + 1 : -1;", true)]
    [InlineData("Other/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "return end + 1 < text.Length ? end + 1 : -1;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "var needed = 2 + excerpt.Length + (configured ? 2 + OmittedMemoryMarker.Length : 0);", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "var needed = 2 + excerpt.Length + (omittedWouldMarker ? 2 + configured.Length : 0);", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "return end + 1 < text.Length ? configuredIndex : -1;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "return end + 1 < configured.Length ? end + 1 : -1;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "return end + 1 < text.Length ? end + 1 : 0;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", "return end + 1 < text.Length ? end + 1 : -1; var limit = configured ? configuredLimit : 0;", true)]
    public void F6_WriterMemory_ExemptsOnlyTheProvenExpressions(string path, string source, bool expected)
    {
        var hits = FallbackScanner.Scan(path, source);
        Assert.Equal(expected, hits.Any(hit => hit.Rule == "F6"));
    }

    [Fact]
    public void WriterMemory_DoesNotHideNearbyFallbackOrClamp()
    {
        const string path = "DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs";
        const string source = """
            var needed = 2 + excerpt.Length + (omittedWouldMarker ? 2 + OmittedMemoryMarker.Length : 0);
            var limit = configured ? configuredLimit : 0;
            return end + 1 < text.Length ? end + 1 : -1;
            var clamped = Math.Max(0, configuredLimit);
            """;

        var hits = FallbackScanner.Scan(path, source);

        Assert.Collection(hits,
            hit => { Assert.Equal("F6", hit.Rule); Assert.Equal(2, hit.Line); },
            hit => { Assert.Equal("F5", hit.Rule); Assert.Equal(4, hit.Line); });
    }

    // D-527 Phase 0C Bucket 4: named infrastructure & compatibility boundaries (Drama-only).
    [Theory]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "_closePolicy = closePolicy ?? DramaClosePolicy.Default;", false)]
    [InlineData("DreamGenClone.Web\\Application\\RolePlay\\Drama\\Orchestration\\DramaStepOrchestrator.cs", "_closePolicy = closePolicy ?? DramaClosePolicy.Default; // D-192", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "_closePolicy = closePolicy ?? customPolicy;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "_otherPolicy = closePolicy ?? DramaClosePolicy.Default;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/Other.cs", "_closePolicy = closePolicy ?? DramaClosePolicy.Default;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Legacy/DramaStepOrchestrator.cs", "_closePolicy = closePolicy ?? DramaClosePolicy.Default;", true)]
    public void F1_OrchestratorClosePolicyDefault_ExemptsOnlyD192Assignment(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F1"));

    [Fact]
    public void F4_OrchestratorOptionalSummaryCatches_ExemptOnlyEmitSummaryFailureBlocks()
    {
        const string path = "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs";
        const string validCatches = """
            try
            {
                return await _close.CloseAsync(request, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                await EmitSummaryFailureAsync(sessionId, stepId, plan.StepIndex, "DRAMA-SUM-001", "timed out", cancellationToken);
                return null;
            }
            catch (TimeoutException)
            {
                await EmitSummaryFailureAsync(sessionId, stepId, plan.StepIndex, "DRAMA-SUM-001", "timed out", cancellationToken);
                return null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                var code = ex is DramaConfigurationException configuration ? configuration.Code : "DRAMA-SUM-002";
                await EmitSummaryFailureAsync(sessionId, stepId, plan.StepIndex, code, ex.Message, cancellationToken);
                return null;
            }
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, validCatches), hit => hit.Rule == "F4");

        // An arbitrary catch (Exception) without EmitSummaryFailureAsync MUST still fire F4.
        const string arbitraryCatch = """
            try { DoWork(); }
            catch (Exception ex)
            {
                Log(ex);
                return null;
            }
            """;
        Assert.Single(FallbackScanner.Scan(path, arbitraryCatch), hit => hit.Rule == "F4");

        // Even a matching D-192 header without EmitSummaryFailureAsync MUST still fire F4.
        const string timeoutWithoutEmit = """
            try { DoWork(); }
            catch (TimeoutException)
            {
                return null;
            }
            """;
        Assert.Single(FallbackScanner.Scan(path, timeoutWithoutEmit), hit => hit.Rule == "F4");

        // Wrong exception type (even with EmitSummaryFailureAsync) MUST still fire F4.
        const string jsonCatchWithEmit = """
            try { DoWork(); }
            catch (JsonException ex)
            {
                await EmitSummaryFailureAsync(sessionId, stepId, plan.StepIndex, "DRAMA-SUM-002", ex.Message, cancellationToken);
                return null;
            }
            """;
        Assert.Single(FallbackScanner.Scan(path, jsonCatchWithEmit), hit => hit.Rule == "F4");

        // Legacy and other Drama files are unaffected.
        Assert.Equal(3, FallbackScanner.Scan("DreamGenClone.Web/Application/RolePlay/Legacy/DramaStepOrchestrator.cs", validCatches).Count(hit => hit.Rule == "F4"));
        Assert.Equal(3, FallbackScanner.Scan("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/Other.cs", validCatches).Count(hit => hit.Rule == "F4"));
    }

    [Fact]
    public void F4_ExtractedFactInvalidJsonCatch_ExemptsOnlyErrorAndNullReturn()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Extraction/ExtractedFact.cs";
        const string valid = """
            try { Parse(); }
            catch (JsonException ex)
            {
                error = $"the extraction response is not valid JSON: {ex.Message}";
                return null;
            }
            """;
        const string missingError = """
            try { Parse(); }
            catch (JsonException ex)
            {
                return null;
            }
            """;
        const string broadException = """
            try { Parse(); }
            catch (Exception ex)
            {
                error = $"the extraction response is not valid JSON: {ex.Message}";
                return null;
            }
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, valid), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan(path, missingError), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan(path, broadException), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Drama/Extraction/Other.cs", valid), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Legacy/ExtractedFact.cs", valid), hit => hit.Rule == "F4");
    }

    [Fact]
    public void F1_StepProseV1SummaryCloseCompat_ExemptsOnlyTheTwoJournalReads()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Rendering/StepProse.cs";
        const string twoLineModern = """
            var summary = OptionalNonBlankString(root, "summary", context)
                ?? OptionalNonBlankString(root, "close", context);
            """;
        const string twoLineLegacy = """
            var summary = OptionalNullableString(root, "close", context)
                ?? OptionalNonBlankString(root, "summary", context);
            """;
        const string singleLineModern = """
            var summary = OptionalNonBlankString(root, "summary", context) ?? OptionalNonBlankString(root, "close", context);
            """;
        const string singleLineLegacy = """
            var summary = OptionalNullableString(root, "close", context) ?? OptionalNonBlankString(root, "summary", context);
            """;
        const string otherFieldFallback = """
            var scene = OptionalNonBlankString(root, "scene", context)
                ?? OptionalNonBlankString(root, "close", context);
            """;
        const string literalFallback = """
            var summary = OptionalNonBlankString(root, "summary", context) ?? "";
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, twoLineModern), hit => hit.Rule == "F1");
        Assert.DoesNotContain(FallbackScanner.Scan(path, twoLineLegacy), hit => hit.Rule == "F1");
        Assert.DoesNotContain(FallbackScanner.Scan(path, singleLineModern), hit => hit.Rule == "F1");
        Assert.DoesNotContain(FallbackScanner.Scan(path, singleLineLegacy), hit => hit.Rule == "F1");
        Assert.Single(FallbackScanner.Scan(path, otherFieldFallback), hit => hit.Rule == "F1");
        Assert.Single(FallbackScanner.Scan(path, literalFallback), hit => hit.Rule == "F1");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Drama/Rendering/Other.cs", twoLineModern), hit => hit.Rule == "F1");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Legacy/StepProse.cs", twoLineModern), hit => hit.Rule == "F1");
    }

    [Fact]
    public void F4_DramaFinishMoveChooserInvalidJsonCatch_ExemptsOnlyStructuredInvalidJsonTuple()
    {
        const string path = "DreamGenClone.Infrastructure/RolePlay/Drama/Llm/DramaFinishMoveChooser.cs";
        const string valid = """
            try { Parse(); }
            catch (JsonException error)
            {
                return (null, "The finish-move chooser's answer was not valid JSON: " + error.Message,
                    JsonSerializer.Serialize(new { move = (string?)null, error = "invalid-json" }, DramaJson.Options));
            }
            """;
        const string substitutedMove = """
            try { Parse(); }
            catch (JsonException error)
            {
                return ("default-move", null, "{}");
            }
            """;
        const string broadException = """
            try { Parse(); }
            catch (Exception error)
            {
                return (null, "The finish-move chooser's answer was not valid JSON: " + error.Message,
                    JsonSerializer.Serialize(new { move = (string?)null, error = "invalid-json" }, DramaJson.Options));
            }
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, valid), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan(path, substitutedMove), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan(path, broadException), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Infrastructure/RolePlay/Drama/Llm/Other.cs", valid), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Infrastructure/RolePlay/Legacy/DramaFinishMoveChooser.cs", valid), hit => hit.Rule == "F4");
    }

    [Fact]
    public void F4_DramaContentSeederCatches_ExemptOnlyBatchValidatorAndD077Pruner()
    {
        const string path = "DreamGenClone.Infrastructure/RolePlay/Drama/Seeding/DramaContentSeeder.cs";
        const string validBatchValidator = """
            foreach (var entry in entries)
            {
                try { Validate(); }
                catch (DramaConfigurationException exception)
                {
                    var file = Path.Combine(dramaContentDirectory, entry.Kind, entry.EntryId + ".md");
                    problems.Add($"{file}: {exception.Message}");
                }
            }

            if (problems.Count > 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-004",
                    "invalid");
            }
            """;
        const string batchWithoutThrow = """
            foreach (var entry in entries)
            {
                try { Validate(); }
                catch (DramaConfigurationException exception)
                {
                    var file = Path.Combine(dramaContentDirectory, entry.Kind, entry.EntryId + ".md");
                    problems.Add($"{file}: {exception.Message}");
                }
            }
            """;
        const string validPruner = """
            try { Validate(); }
            catch (DramaConfigurationException)
            {
                unreadable.Add((entryId, reader.GetString(1), reader.GetInt32(2)));
            }
            """;
        const string arbitraryCatch = """
            try { Validate(); }
            catch (Exception)
            {
                unreadable.Add((entryId, reader.GetString(1), reader.GetInt32(2)));
            }
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, validBatchValidator), hit => hit.Rule == "F4");
        Assert.DoesNotContain(FallbackScanner.Scan(path, validPruner), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan(path, batchWithoutThrow), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan(path, arbitraryCatch), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Infrastructure/RolePlay/Drama/Seeding/Other.cs", validPruner), hit => hit.Rule == "F4");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Infrastructure/RolePlay/Legacy/DramaContentSeeder.cs", validPruner), hit => hit.Rule == "F4");
    }

    // D-527 Phase 0C Bucket 5: demonstrably syntactic non-fallbacks (Drama-only).
    [Theory]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "var minutes = Math.Max(0, currentMinute - memory.ClockMinute);", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/PostEncounterState.cs", "var beats = Math.Max(0, head - returnStep);", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "beatsSinceHisFinish = Math.Max(0, head - newestFinish.StepIndex);", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/PostEncounterState.cs", "var beats = Math.Max(0, rawValue);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/PostEncounterState.cs", "var beats = Math.Max(1, head - returnStep);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ClaimModes.cs", "var ownAccount = Math.Max(0m, 100m - input.Attachment);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/FinishMoveSelector.cs", "total += Math.Max(1, move.Tier);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", "var beats = Math.Max(0, head - returnStep);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/PostEncounterState.cs", "var beats = Math.Max(0, head - returnStep);", true)]
    public void F5_ElapsedTimeAndBeatDeltaMath_ExemptsOnlyProvenSubtractions(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F5"));

    [Theory]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs", "var index = Math.Clamp((int)Math.Floor(draw * tied.Count), 0, tied.Count - 1);", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs", "return Math.Clamp(raw / 100m, 0m, 1m);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs", "return Math.Clamp(0.70m + (0.30m * (exhibitionism / 100m)), 0.70m, 1.0m);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", "var index = Math.Clamp((int)Math.Floor(draw * tied.Count), 0, tied.Count - 1);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/AgentPolicy.cs", "var index = Math.Clamp((int)Math.Floor(draw * tied.Count), 0, tied.Count - 1);", true)]
    public void F5_AgentPolicyTiebreakIndexClamp_ExemptsOnlyTiebreakIndex(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F5"));

    [Theory]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[reserved].Report.Salience, 1m),", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[route].Report.Salience, 1m),", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[follow].Report.Salience, 1m),", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[trail].Report.Salience, 1m),", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[response].Report.Salience, 1m),", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[other].Report.Salience, 1m),", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs", "Salience = Math.Max(evaluations[reserved].Report.Salience, 2m),", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", "Salience = Math.Max(evaluations[reserved].Report.Salience, 1m),", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/StoryletSelector.cs", "Salience = Math.Max(evaluations[reserved].Report.Salience, 1m),", true)]
    public void F5_ReservationSalienceFloor_ExemptsOnlyFiveProvenReservations(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F5"));

    [Theory]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ActiveEncounterRegistry.cs", "return revision == 0 ? 1 : 3;", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ActiveEncounterRegistry.cs", "return revision == 0 ? 1 : 2;", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/Other.cs", "return revision == 0 ? 1 : 3;", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/ActiveEncounterRegistry.cs", "return revision == 0 ? 1 : 3;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/SexualTraitGuide.cs", "return index >= (options.Length * 2) / 3 ? 2 : 1;", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/SexualTraitGuide.cs", "return index >= (options.Length * 2) / 3 ? 2 : 0;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/Other.cs", "return index >= (options.Length * 2) / 3 ? 2 : 1;", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Legacy/SexualTraitGuide.cs", "return index >= (options.Length * 2) / 3 ? 2 : 1;", true)]
    public void F6_LifecycleSortPriorityAndScaleBand_ExemptOnlyProvenMappings(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F6"));

    [Theory]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "VocalBaseline = pin?.Vocal ?? mode.VocalBaseline,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "ExplicitBaseline = pin?.Explicit ?? mode.ExplicitBaseline,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "Adoration = pin?.Adoration ?? mode.Adoration,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "HusbandReference = pin?.HusbandReference ?? mode.HusbandReference,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "VocalBaseline = pin?.Vocal ?? fallbackVocal,", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "Ignition = resolved.Ignition ?? baseline.Ignition,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "SceneCondition = resolved.SceneCondition ?? baseline.SceneCondition,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "Budget = resolved.Budget ?? baseline.Budget,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "Thread = resolved.Thread ?? baseline.Thread,", false)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs", "Situation = resolved.Situation ?? baseline.Situation,", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/DramaStepPlanner.cs", "Thread = selected.Thread ?? original.Thread,", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs", ": FinishStopLine(storylet) ?? storylet.Contract.StopCondition;", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs", ": FinishStopLine(storylet) ?? \"stop\";", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Verification/MustNotDeviations.cs", "clause = FindNegativeMustInclude(plan, detail) ?? FindReportedClause(clauses, detail);", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Verification/MustNotDeviations.cs", "clause = other ?? FindReportedClause(clauses, detail);", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/State/Wardrobe/WardrobeStartResolver.cs", "var locationHints = startOccasion ?? HintsOf(FindLocation(locations, locationId));", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/State/Wardrobe/WardrobeStartResolver.cs", "var locationHints = startOccasion ?? defaultHints;", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs", "var id = string.IsNullOrWhiteSpace(entryId) ? (code ?? string.Empty) : entryId;", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs", "var id = code ?? string.Empty;", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ExposureContext.cs", "var coverKind = hasStateCover ? stateCoverKind : roomPairCover?.ZoneKind ?? stateCoverKind;", false)]
    [InlineData("DreamGenClone.Domain/RolePlay/Drama/Director/ExposureContext.cs", "var coverKind = roomPairCover?.ZoneKind ?? \"none\";", true)]
    [InlineData("DreamGenClone.Web/Application/RolePlay/Legacy/DramaStepOrchestrator.cs", "VocalBaseline = pin?.Vocal ?? mode.VocalBaseline,", true)]
    [InlineData("DreamGenClone.Domain/RolePlay/Legacy/ExposureContext.cs", "var coverKind = hasStateCover ? stateCoverKind : roomPairCover?.ZoneKind ?? stateCoverKind;", true)]
    public void F1_OptionalOverrideAndPinnedReselection_ExemptOnlyExactDocumentedSites(string path, string source, bool expected)
        => Assert.Equal(expected, FallbackScanner.Scan(path, source).Any(hit => hit.Rule == "F1"));

    [Fact]
    public void F1_MustNotDeviations_TwoLineFormExemptsOnlyExactPrecedingLookup()
    {
        const string path = "DreamGenClone.Domain/RolePlay/Drama/Verification/MustNotDeviations.cs";
        const string valid = """
            clause = FindNegativeMustInclude(plan, detail)
                ?? FindReportedClause(clauses, detail);
            """;
        const string wrongPrefix = """
            clause = ParseDeterministicClause(detail)
                ?? FindReportedClause(clauses, detail);
            """;

        Assert.DoesNotContain(FallbackScanner.Scan(path, valid), hit => hit.Rule == "F1");
        Assert.Single(FallbackScanner.Scan(path, wrongPrefix), hit => hit.Rule == "F1");
        Assert.Single(FallbackScanner.Scan("DreamGenClone.Domain/RolePlay/Legacy/MustNotDeviations.cs", valid), hit => hit.Rule == "F1");
    }
}
