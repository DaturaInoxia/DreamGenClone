using System.Text.RegularExpressions;

namespace DreamGenClone.Tests.Architecture;

/// <summary>
/// A fallback hit at a single source location. <see cref="Text"/> is the trimmed source line with whitespace collapsed;
/// multiple hits on the same line are distinguished by their 1-based occurrence when the debt list is built.
/// </summary>
internal sealed record FallbackHit(string File, string Rule, int Line, string Text);

/// <summary>
/// B-176 scanner: detects the six fallback/default patterns (F1..F6) in RP source. It is pure (no file I/O), ignores
/// <c>//</c>/<c>///</c> comments and the contents of string/char literals, and is deterministic so the architecture
/// guard test can require the legacy scan to equal the recorded debt list exactly.
/// </summary>
internal static class FallbackScanner
{
    private static readonly Regex NumericLiteral = new(
        @"^-?(0[xX][0-9a-fA-F]+|0[bB][01]+|\d+(\.\d*)?([eE][+-]?\d+)?([fFdDmMuUlL]*)|\.\d+([eE][+-]?\d+)?([fFdDmM]?))$",
        RegexOptions.Compiled);

    private static readonly Regex ThrowWord = new(@"\bthrow\b", RegexOptions.Compiled);

    private static readonly Regex MathClampCall = new(@"Math\.(?:Max|Min|Clamp)\(", RegexOptions.Compiled);

    private static readonly Regex RecentWindowStartIndex = new(
        @"^\s*var\s+from\s*=\s*(?<call>Math\.Max\(\s*0\s*,\s*request\.Recent\.Count\s*-\s*RecentRepeatWindow\s*\))\s*;",
        RegexOptions.Compiled);

    private static readonly Regex GarmentSearchStartIndex = new(
        @"^\s*var\s+start\s*=\s*readerText\.LastIndexOf\(\s*""\\n\\n""\s*,\s*(?<call>Math\.Max\(\s*at\s*-\s*1\s*,\s*0\s*\))\s*,\s*StringComparison\.Ordinal\s*\)\s*;",
        RegexOptions.Compiled);

    private static readonly Regex OrchestratorElapsedMinutes = new(
        @"^\s*var\s+minutes\s*=\s*(?<call>Math\.Max\(\s*0\s*,\s*currentMinute\s*-\s*memory\.ClockMinute\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PostEncounterElapsedBeats = new(
        @"^\s*var\s+beats\s*=\s*(?<call>Math\.Max\(\s*0\s*,\s*head\s*-\s*returnStep\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StoryletElapsedFinishBeats = new(
        @"^\s*beatsSinceHisFinish\s*=\s*(?<call>Math\.Max\(\s*0\s*,\s*head\s*-\s*newestFinish\.StepIndex\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TiebreakIndexClamp = new(
        @"^\s*var\s+index\s*=\s*(?<call>Math\.Clamp\(\s*\(int\)\s*Math\.Floor\(\s*draw\s*\*\s*tied\.Count\s*\)\s*,\s*0\s*,\s*tied\.Count\s*-\s*1\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ReservationSalienceFloor = new(
        @"^\s*Salience\s*=\s*(?<call>Math\.Max\(\s*evaluations\[(?:reserved|route|follow|trail|response)\]\.Report\.Salience\s*,\s*1m\s*\))\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TernaryQuestion = new(@"\?(?![\?\.\[=])", RegexOptions.Compiled);

    private static readonly Regex BooleanSortKey = new(
        @"\.(?:OrderBy|OrderByDescending|ThenBy|ThenByDescending)\(\s*\w+\s*=>\s*\w+\.\w+\s*\?\s*(?:1\s*:\s*0|0\s*:\s*1)\s*\)",
        RegexOptions.Compiled);

    private static readonly Regex FrequencyCounter = new(
        @"\b(?<map>\w+)\[(?<key>\w+)\]\s*=\s*\k<map>\.TryGetValue\(\s*\k<key>\s*,\s*out\s+var\s+(?<count>\w+)\s*\)\s*\?\s*\k<count>\s*\+\s*1\s*:\s*1(?![\w.])",
        RegexOptions.Compiled);

    private static readonly Regex EncounterFrameBooleanFact = new(
        @"^\s*\[Args\.(?<field>FinishAllowed|RouteRequired|MayRouteToPrivate)\]\s*=\s*frame\.\k<field>\s*\?\s*1m\s*:\s*0m\s*,?\s*$",
        RegexOptions.Compiled);

    private static readonly Regex EncounterFrameNullIdentityDiagnosticPrefix = new(
        @"^\s*_ => throw InvalidValue\(\s*fact\.FactId\s*,\s*Args\.Encounter\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex EncounterFrameNullIdentityDiagnosticValue = new(
        @"^\s*(?<expression>rawEncounter\.ToString\(\)\s*\?\?\s*""\(null\)"")\s*,\s*""a durable encounter id or legacy encounter number""\s*\)\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex EncounterFrameRouteDiagnostic = new(
        @"^\s*throw InvalidValue\(\s*factId\s*,\s*Args\.RouteDestinationId\s*,\s*(?<expression>frame\.RouteDestinationId\s*\?\?\s*""\(absent\)"")\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex EncounterFrameRouteDiagnosticTail = new(
        @"^\s*""a destination paired with routeCompletedAtStep""\);$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetExceededGuard = new(
        @"^\s*if\s*\(\s*body\.Length\s*>\s*budget\s*\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetBlockBrace = new(
        @"^\s*\{\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetBlockClose = new(
        @"^\s*\}\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetDiagnosticName = new(
        @"^\s*var\s+name\s*=\s*(?<expression>diagnosticName\s*\?\?\s*configName)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetExceptionStart = new(
        @"^\s*throw\s+new\s+DramaConfigurationException\(\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetExceptionCode = new(
        @"^\s*""DRAMA-BUD-001""\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetDiagnosticMessage = new(
        @"^\s*\$""prompt section '\{name\}' is \{body\.Length\} characters, over its budget of \{budget\} characters""\s*$",
        RegexOptions.Compiled);

    private static readonly Regex PromptBudgetConfigMessage = new(
        @"^\s*\+\s*\$"" \(EngineSettings\.sectionBudgets\.\{configName\}\); shorten the content or raise the configured budget\.""\)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryMethod = new(
        @"^\s*private static DramaConfigurationException MissingTimeframeMemory\(string entryId, string\? field\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryDiagnosticField = new(
        @"^\s*var fieldName = (?<expression>field\s*\?\?\s*""historyWindow\.memory"");\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryExceptionStart = new(
        @"^\s*return new DramaConfigurationException\(\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryExceptionCode = new(
        @"^\s*""DRAMA-CFG-002""\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryDiagnosticMessage = new(
        @"^\s*\$""Kind='\{CatalogKinds\.TimeframeProfile\}', EntryId='\{entryId\}', Field='\{fieldName\}': is required ""\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryDiagnosticMessageContinuation = new(
        @"^\s*\+\s*""\(fullRecentBeats, excerptOlderBeats, excerptSentences, excerptMaxChars\); a timeframe without writer-memory ""\s*$",
        RegexOptions.Compiled);

    private static readonly Regex TimeframeMemoryDiagnosticMessageFinal = new(
        @"^\s*\+\s*""tier settings is not valid and has no code default\.""\);\s*$",
        RegexOptions.Compiled);

    private static readonly Regex FinishChooserFailureGuard = new(
        @"^\s*if\s*\(\s*result\.MoveKey\s+is\s+null\s*\|\|\s*result\.Error\s+is\s*\{\s*Length\s*:\s*>\s*0\s*\}\s*\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex FinishChooserExceptionStart = new(
        @"^\s*throw new DramaConfigurationException\(\s*$",
        RegexOptions.Compiled);

    private static readonly Regex FinishChooserExceptionCode = new(
        @"^\s*""DRAMA-FINISH-001""\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex FinishChooserDiagnosticMessage = new(
        @"^\s*\$""The finish-move chooser returned no usable move for '\{storylet\.Id\}' at step '\{journal\.StepId\}': ""\s*$",
        RegexOptions.Compiled);

    private static readonly Regex FinishChooserDiagnosticError = new(
        @"^\s*\+\s*\((?<expression>result\.Error\s*\?\?\s*""no move key"")\)\);\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ActStagingExposureDiagnostic = new(
        @"^\s*var\s+reading\s*=\s*ActExposure\.For\(\s*storylet\s*,\s*(?<expression>entryId\s*\?\?\s*""\(act\)"")\s*\)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex DisplayWitnessRecordedMode = new(
        @"^\s*(?<expression>mode\s*\?\?\s*""auto"")\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex DisplayWitnessDecisionConstruction = new(
        @"^\s*return\s+new\s+DisplayWitnessDecision\(\s*husband\.AgentId\s*,\s*wifeId\s*,\s*otherId\s*,\s*storylet\.Id\s*,\s*mode\s*\?\?\s*""auto""\s*,\s*propensity\s*,\s*perception\s*,\s*knowledge\s*,\s*response\s*,\s*drive\s*,\s*reading\s*,\s*risk\.Risk\s*,\s*risk\.ThrillBonus\s*,\s*control\s*,\s*clauses\.MustInclude\s*,\s*clauses\.MustNot\s*,\s*effects\s*,\s*draw\s*\)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex EncounterAxesParticipantCount = new(
        @"^\s*\+\s*\(participants\.HusbandRole\s*==\s*EncounterHusbandRole\.Participant\s*\?\s*1\s*:\s*0\)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex SceneOpenCounter = new(
        @"^\s*sceneNumber\s*:\s*sceneBrief\.SceneNumber\s*\+\s*\(sceneBrief\.SceneOpens\s*\?\s*1\s*:\s*0\)\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex MemoryMarkerLength = new(
        @"^\s*var\s+needed\s*=\s*2\s*\+\s*excerpt\.Length\s*\+\s*\(omittedWouldMarker\s*\?\s*2\s*\+\s*OmittedMemoryMarker\.Length\s*:\s*0\)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex MemorySentenceCutIndex = new(
        @"^\s*return\s+end\s*\+\s*1\s*<\s*text\.Length\s*\?\s*end\s*\+\s*1\s*:\s*-1\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex LifecycleSortPriority = new(
        @"^\s*return\s+revision\s*==\s*0\s*\?\s*1\s*:\s*3\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ScaleBandMapping = new(
        @"^\s*return\s+index\s*>=\s*\(\s*options\.Length\s*\*\s*2\s*\)\s*/\s*3\s*\?\s*2\s*:\s*1\s*;\s*$",
        RegexOptions.Compiled);

    // Bucket 4 & Bucket 5 Drama-only coalescing patterns.
    private static readonly Regex OrchestratorClosePolicyDefault = new(
        @"^\s*_closePolicy\s*=\s*(?<expression>closePolicy\s*\?\?\s*DramaClosePolicy\.Default)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex SpeechPinOverride = new(
        @"^\s*(?:VocalBaseline\s*=\s*pin\?\.Vocal\s*\?\?\s*mode\.VocalBaseline|ExplicitBaseline\s*=\s*pin\?\.Explicit\s*\?\?\s*mode\.ExplicitBaseline|Adoration\s*=\s*pin\?\.Adoration\s*\?\?\s*mode\.Adoration|HusbandReference\s*=\s*pin\?\.HusbandReference\s*\?\?\s*mode\.HusbandReference)\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex WithIgnitionPreservation = new(
        @"^\s*(?<prop>Ignition|SceneCondition|Budget|Thread)\s*=\s*resolved\.\k<prop>\s*\?\?\s*baseline\.\k<prop>\s*,\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StepProseSummaryFallbackPrefix = new(
        @"^\s*var\s+summary\s*=\s*OptionalNonBlankString\(\s*root\s*,\s*""summary""\s*,\s*context\s*\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StepProseSummaryFallbackSuffix = new(
        @"^\s*(?<expression>\?\?\s*OptionalNonBlankString\(\s*root\s*,\s*""close""\s*,\s*context\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StepProseSummaryFallbackSingleLine = new(
        @"^\s*(?:var\s+summary\s*=\s*)?OptionalNonBlankString\(\s*root\s*,\s*""summary""\s*,\s*context\s*\)\s*(?<expression>\?\?\s*OptionalNonBlankString\(\s*root\s*,\s*""close""\s*,\s*context\s*\))\s*;?\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StepProseCloseFallbackPrefix = new(
        @"^\s*var\s+summary\s*=\s*OptionalNullableString\(\s*root\s*,\s*""close""\s*,\s*context\s*\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StepProseCloseFallbackSuffix = new(
        @"^\s*(?<expression>\?\?\s*OptionalNonBlankString\(\s*root\s*,\s*""summary""\s*,\s*context\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex StepProseCloseFallbackSingleLine = new(
        @"^\s*(?:var\s+summary\s*=\s*)?OptionalNullableString\(\s*root\s*,\s*""close""\s*,\s*context\s*\)\s*(?<expression>\?\?\s*OptionalNonBlankString\(\s*root\s*,\s*""summary""\s*,\s*context\s*\))\s*;?\s*$",
        RegexOptions.Compiled);

    private static readonly Regex FinishStopLineOverride = new(
        @"^\s*:\s*(?<expression>FinishStopLine\(\s*storylet\s*\)\s*\?\?\s*storylet\.Contract\.StopCondition)\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex MustNotDeviationPrefix = new(
        @"^\s*clause\s*=\s*FindNegativeMustInclude\(\s*plan\s*,\s*detail\s*\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex MustNotDeviationSuffix = new(
        @"^\s*(?<expression>\?\?\s*FindReportedClause\(\s*clauses\s*,\s*detail\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex MustNotDeviationSingleLine = new(
        @"^\s*(?:clause\s*=\s*)?FindNegativeMustInclude\(\s*plan\s*,\s*detail\s*\)\s*(?<expression>\?\?\s*FindReportedClause\(\s*clauses\s*,\s*detail\s*\))\s*;?\s*$",
        RegexOptions.Compiled);

    private static readonly Regex WardrobeStartOccasionOverride = new(
        @"^\s*var\s+locationHints\s*=\s*(?<expression>startOccasion\s*\?\?\s*HintsOf\(\s*FindLocation\(\s*locations\s*,\s*locationId\s*\)\s*\))\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ActStagingEntryIdOrCode = new(
        @"^\s*var\s+id\s*=\s*string\.IsNullOrWhiteSpace\(\s*entryId\s*\)\s*\?\s*\(\s*(?<expression>code\s*\?\?\s*string\.Empty)\s*\)\s*:\s*entryId\s*;\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ExposureRoomPairCoverOverride = new(
        @"^\s*var\s+coverKind\s*=\s*hasStateCover\s*\?\s*stateCoverKind\s*:\s*(?<expression>roomPairCover\?\.ZoneKind\s*\?\?\s*stateCoverKind)\s*;\s*$",
        RegexOptions.Compiled);

    // Bucket 4 Drama-only catch patterns.
    private static readonly Regex SummaryCanceledCatchHeader = new(
        @"^catch\s*\(\s*OperationCanceledException\s*\)\s*when\s*\(\s*!cancellationToken\.IsCancellationRequested\s*\)$",
        RegexOptions.Compiled);

    private static readonly Regex SummaryTimeoutCatchHeader = new(
        @"^catch\s*\(\s*TimeoutException\s*\)$",
        RegexOptions.Compiled);

    private static readonly Regex SummaryGeneralCatchHeader = new(
        @"^catch\s*\(\s*Exception\s+(?<ex>\w+)\s*\)\s*when\s*\(\s*\k<ex>\s+is\s+not\s+OperationCanceledException\s*\|\|\s*!cancellationToken\.IsCancellationRequested\s*\)$",
        RegexOptions.Compiled);

    private static readonly Regex EmitSummaryFailureCall = new(
        @"\bawait\s+EmitSummaryFailureAsync\s*\(",
        RegexOptions.Compiled);

    private static readonly Regex ReturnNullStatement = new(
        @"\breturn\s+null\s*;",
        RegexOptions.Compiled);

    private static readonly Regex JsonExceptionCatchHeader = new(
        @"^catch\s*\(\s*JsonException\s+(?<ex>\w+)\s*\)$",
        RegexOptions.Compiled);

    private static readonly Regex SeederNamedConfigCatchHeader = new(
        @"^catch\s*\(\s*DramaConfigurationException\s+(?<ex>\w+)\s*\)$",
        RegexOptions.Compiled);

    private static readonly Regex SeederUnnamedConfigCatchHeader = new(
        @"^catch\s*\(\s*DramaConfigurationException\s*\)$",
        RegexOptions.Compiled);

    private static readonly Regex SeederBatchThrowTail = new(
        @"^\}\s*if\s*\(\s*problems\.Count\s*>\s*0\s*\)\s*\{\s*throw\s+new\s+DramaConfigurationException\(\s*""DRAMA-SEED-004""\s*,",
        RegexOptions.Compiled);

    private static readonly Regex SeederPrunerCatchBody = new(
        @"^unreadable\.Add\(\s*\(\s*entryId\s*,\s*reader\.GetString\(\s*1\s*\)\s*,\s*reader\.GetInt32\(\s*2\s*\)\s*\)\s*\)\s*;$",
        RegexOptions.Compiled);

    private static readonly HashSet<string> NullableTypeKeywords = new(StringComparer.Ordinal)
    {
        "int", "uint", "long", "ulong", "short", "ushort", "byte", "sbyte",
        "decimal", "double", "float", "bool", "char", "DateTime", "TimeSpan", "Guid",
    };

    public static IReadOnlyList<FallbackHit> Scan(string relativePath, string source)
    {
        var path = relativePath.Replace('\\', '/');
        var hits = new List<FallbackHit>();

        var rawLines = source.Replace("\r\n", "\n").Split('\n');
        var processedLines = new string[rawLines.Length];
        for (var i = 0; i < rawLines.Length; i++)
        {
            processedLines[i] = BlankStringsAndComments(rawLines[i]);
        }

        for (var i = 0; i < processedLines.Length; i++)
        {
            var lineNo = i + 1;
            var processed = processedLines[i];
            if (string.IsNullOrWhiteSpace(processed))
            {
                continue;
            }

            var text = Collapse(rawLines[i]);

            foreach (Match m in MathClampCall.Matches(processed))
            {
                // The regex includes the opening '(' in the match, so the parenthesis index is one before the end.
                if (HasNumericLiteralArgument(processed, m.Index + m.Length - 1)
                    && !IsKnownNonFallbackMathCall(path, rawLines[i], processed, m.Index))
                {
                    hits.Add(new FallbackHit(path, "F5", lineNo, text));
                }
            }

            foreach (Match m in TernaryQuestion.Matches(processed))
            {
                if (IsNullableQuestionMark(processed, m.Index))
                {
                    continue;
                }

                var colon = FindMatchingTernaryColon(processed, m.Index + 1);
                if (colon < 0)
                {
                    continue;
                }

                if (FalseBranchIsNumericLiteral(processed, colon + 1)
                    && !IsKnownNonFallbackTernary(path, processed, m.Index))
                {
                    hits.Add(new FallbackHit(path, "F6", lineNo, text));
                }
            }

            var idx = 0;
            while ((idx = processed.IndexOf("??=", idx, StringComparison.Ordinal)) >= 0)
            {
                hits.Add(new FallbackHit(path, "F2", lineNo, text));
                idx += 3;
            }

            for (var q = 0; q < processed.Length - 1; q++)
            {
                if (processed[q] != '?' || processed[q + 1] != '?')
                {
                    continue;
                }

                if (q + 2 < processed.Length && processed[q + 2] == '=')
                {
                    continue; // ??= is F2
                }

                if (FollowedByThrow(processed, q + 2)
                    || IsKnownNonFallbackCoalescing(path, rawLines, processedLines, i, q))
                {
                    continue;
                }

                hits.Add(new FallbackHit(path, "F1", lineNo, text));
            }

            idx = 0;
            while ((idx = processed.IndexOf("GetValueOrDefault(", idx, StringComparison.Ordinal)) >= 0)
            {
                hits.Add(new FallbackHit(path, "F3", lineNo, text));
                idx += "GetValueOrDefault(".Length;
            }
        }

        ScanCatchBlocks(rawLines, processedLines, path, hits);

        return hits;
    }

    private static bool IsKnownNonFallbackMathCall(string path, string rawLine, string processedLine, int callIndex)
    {
        // Keep the legacy debt scan byte-for-byte stable; these classifications concern Drama code only.
        if (!FallbackScope.IsDrama(path))
        {
            return false;
        }

        static bool MatchesCall(Regex pattern, string line, int index)
        {
            var match = pattern.Match(line);
            return match.Success && match.Groups["call"].Index == index;
        }

        return path switch
        {
            "DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs" =>
                MatchesCall(RecentWindowStartIndex, rawLine, callIndex)
                || MatchesCall(StoryletElapsedFinishBeats, processedLine, callIndex)
                || MatchesCall(ReservationSalienceFloor, processedLine, callIndex),
            "DreamGenClone.Domain/RolePlay/Drama/Extraction/GarmentClaimGrounding.cs" =>
                MatchesCall(GarmentSearchStartIndex, rawLine, callIndex),
            "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs" =>
                MatchesCall(OrchestratorElapsedMinutes, processedLine, callIndex),
            "DreamGenClone.Domain/RolePlay/Drama/Director/PostEncounterState.cs" =>
                MatchesCall(PostEncounterElapsedBeats, processedLine, callIndex),
            "DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs" =>
                MatchesCall(TiebreakIndexClamp, processedLine, callIndex),
            _ => false,
        };
    }

    private static bool IsKnownNonFallbackTernary(string path, string line, int questionIndex)
    {
        // Keep the legacy debt scan byte-for-byte stable; these classifications concern Drama code only.
        if (!FallbackScope.IsDrama(path))
        {
            return false;
        }

        static bool ContainsQuestion(Match match, int index)
            => match.Success && index >= match.Index && index < match.Index + match.Length;

        return ContainsQuestion(BooleanSortKey.Match(line), questionIndex)
            || ContainsQuestion(FrequencyCounter.Match(line), questionIndex)
            || (path.EndsWith("/Director/EncounterFrame.cs", StringComparison.Ordinal)
                && ContainsQuestion(EncounterFrameBooleanFact.Match(line), questionIndex))
            || (path.EndsWith("/Director/EncounterAxes.cs", StringComparison.Ordinal)
                && ContainsQuestion(EncounterAxesParticipantCount.Match(line), questionIndex))
            || (path.EndsWith("/Orchestration/DramaStepOrchestrator.cs", StringComparison.Ordinal)
                && ContainsQuestion(SceneOpenCounter.Match(line), questionIndex))
            || (path.Equals("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs", StringComparison.Ordinal)
                && (ContainsQuestion(MemoryMarkerLength.Match(line), questionIndex)
                    || ContainsQuestion(MemorySentenceCutIndex.Match(line), questionIndex)))
            || (path.Equals("DreamGenClone.Domain/RolePlay/Drama/Director/ActiveEncounterRegistry.cs", StringComparison.Ordinal)
                && ContainsQuestion(LifecycleSortPriority.Match(line), questionIndex))
            || (path.Equals("DreamGenClone.Web/Application/RolePlay/Drama/Prompts/SexualTraitGuide.cs", StringComparison.Ordinal)
                && ContainsQuestion(ScaleBandMapping.Match(line), questionIndex));
    }

    private static bool IsKnownNonFallbackCoalescing(
        string path,
        string[] rawLines,
        string[] processedLines,
        int lineIndex,
        int questionIndex)
    {
        // Keep the legacy debt scan byte-for-byte stable; these classifications concern Drama code only.
        if (!FallbackScope.IsDrama(path))
        {
            return false;
        }

        static bool ContainsQuestion(Match match, int index)
            => match.Success
                && index >= match.Groups["expression"].Index
                && index < match.Groups["expression"].Index + match.Groups["expression"].Length;

        static bool ContainsQuestionInFullMatch(Match match, int index)
            => match.Success && index >= match.Index && index < match.Index + match.Length;

        var rawLine = rawLines[lineIndex];
        var processedLine = processedLines[lineIndex];

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Director/DisplayWitness.cs",
                StringComparison.Ordinal))
        {
            return lineIndex >= 5
                && lineIndex + 13 < rawLines.Length
                && ContainsQuestion(DisplayWitnessRecordedMode.Match(rawLine), questionIndex)
                && DisplayWitnessDecisionConstruction.IsMatch(string.Join("\n", rawLines.Skip(lineIndex - 5).Take(19)));
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs",
                StringComparison.Ordinal))
        {
            return ContainsQuestion(ActStagingExposureDiagnostic.Match(rawLine), questionIndex)
                || ContainsQuestion(ActStagingEntryIdOrCode.Match(processedLine), questionIndex);
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Director/EncounterFrame.cs",
                StringComparison.Ordinal))
        {
            if (lineIndex > 0
                && EncounterFrameNullIdentityDiagnosticPrefix.IsMatch(rawLines[lineIndex - 1])
                && ContainsQuestion(EncounterFrameNullIdentityDiagnosticValue.Match(rawLine), questionIndex))
            {
                return true;
            }

            return lineIndex + 1 < rawLines.Length
                && EncounterFrameRouteDiagnosticTail.IsMatch(rawLines[lineIndex + 1])
                && ContainsQuestion(EncounterFrameRouteDiagnostic.Match(rawLine), questionIndex);
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs",
                StringComparison.Ordinal))
        {
            if (lineIndex < 2 || lineIndex + 6 >= rawLines.Length)
            {
                return false;
            }

            var timeframeMemoryExpression = TimeframeMemoryDiagnosticField.Match(rawLine);
            return ContainsQuestion(timeframeMemoryExpression, questionIndex)
                && TimeframeMemoryMethod.IsMatch(rawLines[lineIndex - 2])
                && PromptBudgetBlockBrace.IsMatch(rawLines[lineIndex - 1])
                && TimeframeMemoryExceptionStart.IsMatch(rawLines[lineIndex + 1])
                && TimeframeMemoryExceptionCode.IsMatch(rawLines[lineIndex + 2])
                && TimeframeMemoryDiagnosticMessage.IsMatch(rawLines[lineIndex + 3])
                && TimeframeMemoryDiagnosticMessageContinuation.IsMatch(rawLines[lineIndex + 4])
                && TimeframeMemoryDiagnosticMessageFinal.IsMatch(rawLines[lineIndex + 5])
                && PromptBudgetBlockClose.IsMatch(rawLines[lineIndex + 6]);
        }

        if (path.Equals(
                "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs",
                StringComparison.Ordinal))
        {
            if (ContainsQuestion(OrchestratorClosePolicyDefault.Match(processedLine), questionIndex)
                || ContainsQuestionInFullMatch(SpeechPinOverride.Match(processedLine), questionIndex)
                || ContainsQuestionInFullMatch(WithIgnitionPreservation.Match(processedLine), questionIndex))
            {
                return true;
            }

            if (lineIndex < 5 || lineIndex + 1 >= rawLines.Length)
            {
                return false;
            }

            var finishChooserExpression = FinishChooserDiagnosticError.Match(rawLine);
            return ContainsQuestion(finishChooserExpression, questionIndex)
                && FinishChooserFailureGuard.IsMatch(rawLines[lineIndex - 5])
                && PromptBudgetBlockBrace.IsMatch(rawLines[lineIndex - 4])
                && FinishChooserExceptionStart.IsMatch(rawLines[lineIndex - 3])
                && FinishChooserExceptionCode.IsMatch(rawLines[lineIndex - 2])
                && FinishChooserDiagnosticMessage.IsMatch(rawLines[lineIndex - 1])
                && PromptBudgetBlockClose.IsMatch(rawLines[lineIndex + 1]);
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Rendering/StepProse.cs",
                StringComparison.Ordinal))
        {
            return ContainsQuestion(StepProseSummaryFallbackSingleLine.Match(rawLine), questionIndex)
                || ContainsQuestion(StepProseCloseFallbackSingleLine.Match(rawLine), questionIndex)
                || (lineIndex > 0
                    && StepProseSummaryFallbackPrefix.IsMatch(rawLines[lineIndex - 1])
                    && ContainsQuestion(StepProseSummaryFallbackSuffix.Match(rawLine), questionIndex))
                || (lineIndex > 0
                    && StepProseCloseFallbackPrefix.IsMatch(rawLines[lineIndex - 1])
                    && ContainsQuestion(StepProseCloseFallbackSuffix.Match(rawLine), questionIndex));
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs",
                StringComparison.Ordinal))
        {
            return ContainsQuestion(FinishStopLineOverride.Match(processedLine), questionIndex);
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Verification/MustNotDeviations.cs",
                StringComparison.Ordinal))
        {
            return ContainsQuestion(MustNotDeviationSingleLine.Match(processedLine), questionIndex)
                || (lineIndex > 0
                    && MustNotDeviationPrefix.IsMatch(processedLines[lineIndex - 1])
                    && ContainsQuestion(MustNotDeviationSuffix.Match(processedLine), questionIndex));
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/State/Wardrobe/WardrobeStartResolver.cs",
                StringComparison.Ordinal))
        {
            return ContainsQuestion(WardrobeStartOccasionOverride.Match(processedLine), questionIndex);
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Director/ExposureContext.cs",
                StringComparison.Ordinal))
        {
            return ContainsQuestion(ExposureRoomPairCoverOverride.Match(processedLine), questionIndex);
        }

        if (!path.Equals(
                "DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs",
                StringComparison.Ordinal)
            || lineIndex < 2
            || lineIndex + 5 >= rawLines.Length)
        {
            return false;
        }

        var promptBudgetExpression = PromptBudgetDiagnosticName.Match(rawLine);
        return ContainsQuestion(promptBudgetExpression, questionIndex)
            && PromptBudgetExceededGuard.IsMatch(rawLines[lineIndex - 2])
            && PromptBudgetBlockBrace.IsMatch(rawLines[lineIndex - 1])
            && PromptBudgetExceptionStart.IsMatch(rawLines[lineIndex + 1])
            && PromptBudgetExceptionCode.IsMatch(rawLines[lineIndex + 2])
            && PromptBudgetDiagnosticMessage.IsMatch(rawLines[lineIndex + 3])
            && PromptBudgetConfigMessage.IsMatch(rawLines[lineIndex + 4])
            && PromptBudgetBlockClose.IsMatch(rawLines[lineIndex + 5]);
    }

    private static bool FollowedByThrow(string line, int start)
    {
        var i = start;
        while (i < line.Length && char.IsWhiteSpace(line[i]))
        {
            i++;
        }

        const string keyword = "throw";
        if (i + keyword.Length > line.Length)
        {
            return false;
        }

        if (!line.AsSpan(i, keyword.Length).SequenceEqual(keyword))
        {
            return false;
        }

        var after = i + keyword.Length;
        return after >= line.Length || (!char.IsLetterOrDigit(line[after]) && line[after] != '_');
    }

    private static bool HasNumericLiteralArgument(string line, int openParenIndex)
    {
        var close = MatchDelimiter(line, openParenIndex, '(', ')');
        if (close < 0)
        {
            close = line.Length;
        }

        var inner = line[(openParenIndex + 1)..close];
        foreach (var raw in SplitTopLevel(inner, ','))
        {
            var arg = raw.Trim();
            if (arg.Length == 0)
            {
                continue;
            }

            if (NumericLiteral.IsMatch(arg))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNullableQuestionMark(string line, int qIndex)
    {
        // A '?' that follows a value-type keyword is a nullable annotation (int?, decimal?), not a ternary.
        var end = qIndex;
        var start = end;
        while (start > 0 && (char.IsLetterOrDigit(line[start - 1]) || line[start - 1] == '_'))
        {
            start--;
        }

        return end > start && NullableTypeKeywords.Contains(line[start..end]);
    }

    private static int FindMatchingTernaryColon(string line, int from)
    {
        var depth = 0;
        for (var j = from; j < line.Length; j++)
        {
            var c = line[j];
            if (c == '?' && j + 1 < line.Length && line[j + 1] is not ('?' or '.' or '[' or '='))
            {
                depth++;
            }
            else if (c == ':')
            {
                if (depth == 0)
                {
                    return j;
                }

                depth--;
            }
        }

        return -1;
    }

    private static bool FalseBranchIsNumericLiteral(string line, int from)
    {
        var i = from;
        while (i < line.Length && char.IsWhiteSpace(line[i]))
        {
            i++;
        }

        var start = i;
        while (i < line.Length && ";,)]}".IndexOf(line[i]) < 0)
        {
            i++;
        }

        var token = line[start..i].Trim();
        return token.Length > 0 && NumericLiteral.IsMatch(token);
    }

    private static void ScanCatchBlocks(string[] rawLines, string[] processedLines, string path, List<FallbackHit> hits)
    {
        var text = string.Join('\n', processedLines);
        var rawText = string.Join('\n', rawLines);
        var lineOfPosition = new int[text.Length];
        var lineNo = 1;
        for (var i = 0; i < text.Length; i++)
        {
            lineOfPosition[i] = lineNo;
            if (text[i] == '\n')
            {
                lineNo++;
            }
        }

        var idx = 0;
        while (idx < text.Length)
        {
            idx = FindWord(text, "catch", idx);
            if (idx < 0)
            {
                break;
            }

            if (idx > 0 && text[idx - 1] == '@')
            {
                idx += "catch".Length;
                continue;
            }

            var openBrace = FindOpenBraceAfterCatch(text, idx);
            if (openBrace < 0)
            {
                idx += "catch".Length;
                continue;
            }

            var closeBrace = MatchDelimiter(text, openBrace, '{', '}');
            if (closeBrace < 0)
            {
                idx += "catch".Length;
                continue;
            }

            var body = text[(openBrace + 1)..closeBrace];
            if (!ThrowWord.IsMatch(body)
                && !IsKnownNonFallbackCatch(path, text, rawText, idx, openBrace, closeBrace))
            {
                var line = lineOfPosition[idx] - 1;
                var raw = line >= 0 && line < rawLines.Length ? rawLines[line] : string.Empty;
                hits.Add(new FallbackHit(path, "F4", lineOfPosition[idx], Collapse(raw)));
            }

            idx = closeBrace + 1;
        }
    }

    private static bool IsKnownNonFallbackCatch(
        string path,
        string processedText,
        string rawText,
        int catchIdx,
        int openBrace,
        int closeBrace)
    {
        // Keep the legacy debt scan byte-for-byte stable; these classifications concern Drama code only.
        if (!FallbackScope.IsDrama(path))
        {
            return false;
        }

        var header = Collapse(processedText[catchIdx..openBrace]);
        var processedBody = processedText[(openBrace + 1)..closeBrace];
        var rawBody = Collapse(rawText[(openBrace + 1)..closeBrace]);

        if (path.Equals(
                "DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs",
                StringComparison.Ordinal))
        {
            var isD192SummaryHeader = SummaryCanceledCatchHeader.IsMatch(header)
                || SummaryTimeoutCatchHeader.IsMatch(header)
                || SummaryGeneralCatchHeader.IsMatch(header);
            return isD192SummaryHeader
                && EmitSummaryFailureCall.IsMatch(processedBody)
                && ReturnNullStatement.IsMatch(processedBody);
        }

        if (path.Equals(
                "DreamGenClone.Domain/RolePlay/Drama/Extraction/ExtractedFact.cs",
                StringComparison.Ordinal))
        {
            var headerMatch = JsonExceptionCatchHeader.Match(header);
            if (!headerMatch.Success)
            {
                return false;
            }

            var ex = Regex.Escape(headerMatch.Groups["ex"].Value);
            return Regex.IsMatch(
                rawBody,
                $@"^error\s*=\s*\$""the extraction response is not valid JSON: \{{{ex}\.Message\}}""\s*;\s*return\s+null\s*;$");
        }

        if (path.Equals(
                "DreamGenClone.Infrastructure/RolePlay/Drama/Llm/DramaFinishMoveChooser.cs",
                StringComparison.Ordinal))
        {
            var headerMatch = JsonExceptionCatchHeader.Match(header);
            if (!headerMatch.Success)
            {
                return false;
            }

            var ex = Regex.Escape(headerMatch.Groups["ex"].Value);
            return Regex.IsMatch(
                rawBody,
                $@"^return\s*\(\s*null\s*,\s*""The finish-move chooser's answer was not valid JSON:\s*""\s*\+\s*{ex}\.Message\s*,\s*JsonSerializer\.Serialize\(\s*new\s*\{{\s*move\s*=\s*\(string\?\)null\s*,\s*error\s*=\s*""invalid-json""\s*\}}\s*,\s*DramaJson\.Options\s*\)\s*\)\s*;$");
        }

        if (path.Equals(
                "DreamGenClone.Infrastructure/RolePlay/Drama/Seeding/DramaContentSeeder.cs",
                StringComparison.Ordinal))
        {
            var namedMatch = SeederNamedConfigCatchHeader.Match(header);
            if (namedMatch.Success)
            {
                var ex = Regex.Escape(namedMatch.Groups["ex"].Value);
                var bodyMatches = Regex.IsMatch(
                    rawBody,
                    $@"^var\s+file\s*=\s*Path\.Combine\(\s*dramaContentDirectory\s*,\s*entry\.Kind\s*,\s*entry\.EntryId\s*\+\s*""\.md""\s*\)\s*;\s*problems\.Add\(\s*\$""\{{file\}}: \{{{ex}\.Message\}}""\s*\)\s*;$");
                if (!bodyMatches)
                {
                    return false;
                }

                var tailLength = Math.Min(300, rawText.Length - (closeBrace + 1));
                var tail = tailLength > 0 ? Collapse(rawText.Substring(closeBrace + 1, tailLength)) : string.Empty;
                return SeederBatchThrowTail.IsMatch(tail);
            }

            return SeederUnnamedConfigCatchHeader.IsMatch(header)
                && SeederPrunerCatchBody.IsMatch(rawBody);
        }

        return false;
    }

    private static int FindWord(string text, string word, int start)
    {
        var idx = text.IndexOf(word, start, StringComparison.Ordinal);
        while (idx >= 0)
        {
            var beforeOk = idx == 0 || (!char.IsLetterOrDigit(text[idx - 1]) && text[idx - 1] != '_');
            var after = idx + word.Length;
            var afterOk = after >= text.Length || (!char.IsLetterOrDigit(text[after]) && text[after] != '_');
            if (beforeOk && afterOk)
            {
                return idx;
            }

            idx = text.IndexOf(word, idx + 1, StringComparison.Ordinal);
        }

        return -1;
    }

    private static int FindOpenBraceAfterCatch(string text, int catchIdx)
    {
        var i = catchIdx + "catch".Length;
        while (i < text.Length && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        if (i < text.Length && text[i] == '(')
        {
            var close = MatchDelimiter(text, i, '(', ')');
            if (close < 0)
            {
                return -1;
            }

            i = close + 1;
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
        }

        // Optional exception filter: catch (...) when (...)
        if (i + 4 <= text.Length && text.AsSpan(i, 4).SequenceEqual("when"))
        {
            var afterWhen = i + 4;
            if (afterWhen >= text.Length || (!char.IsLetterOrDigit(text[afterWhen]) && text[afterWhen] != '_'))
            {
                i = afterWhen;
                while (i < text.Length && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }

                if (i < text.Length && text[i] == '(')
                {
                    var close = MatchDelimiter(text, i, '(', ')');
                    if (close < 0)
                    {
                        return -1;
                    }

                    i = close + 1;
                    while (i < text.Length && char.IsWhiteSpace(text[i]))
                    {
                        i++;
                    }
                }
            }
        }

        return i < text.Length && text[i] == '{' ? i : -1;
    }

    private static int MatchDelimiter(string text, int openIdx, char open, char close)
    {
        var depth = 0;
        for (var i = openIdx; i < text.Length; i++)
        {
            var c = text[i];
            if (c == open)
            {
                depth++;
            }
            else if (c == close)
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static IEnumerable<string> SplitTopLevel(string text, char separator)
    {
        var results = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == separator && depth == 0)
            {
                results.Add(text[start..i]);
                start = i + 1;
            }
        }

        results.Add(text[start..]);
        return results;
    }

    private static string Collapse(string text) => Regex.Replace(text.Trim(), @"\s+", " ");

    private static string BlankStringsAndComments(string line)
    {
        var buffer = line.ToCharArray();
        var i = 0;
        var n = line.Length;

        while (i < n)
        {
            var c = line[i];

            if (c == '/' && i + 1 < n && line[i + 1] == '/')
            {
                for (var j = i; j < n; j++)
                {
                    buffer[j] = ' ';
                }

                break;
            }

            if (c == '\'')
            {
                i = BlankCharLiteral(line, buffer, i);
                continue;
            }

            if (c == '"')
            {
                var run = 1;
                while (i + run < n && line[i + run] == '"')
                {
                    run++;
                }

                if (run >= 3)
                {
                    i = BlankRawString(line, buffer, i, run);
                }
                else
                {
                    i = BlankQuotedString(line, buffer, i, IsVerbatim(line, i));
                }

                continue;
            }

            i++;
        }

        return new string(buffer);
    }

    private static bool IsVerbatim(string line, int quoteIdx)
    {
        if (quoteIdx > 0 && line[quoteIdx - 1] == '@')
        {
            return true;
        }

        return quoteIdx > 1 && line[quoteIdx - 1] == '$' && line[quoteIdx - 2] == '@';
    }

    private static int BlankCharLiteral(string line, char[] buffer, int start)
    {
        var i = start + 1;
        while (i < line.Length)
        {
            if (line[i] == '\\' && i + 1 < line.Length)
            {
                buffer[i] = ' ';
                buffer[i + 1] = ' ';
                i += 2;
                continue;
            }

            if (line[i] == '\'')
            {
                for (var j = start; j <= i; j++)
                {
                    buffer[j] = ' ';
                }

                return i + 1;
            }

            buffer[i] = ' ';
            i++;
        }

        for (var j = start; j < line.Length; j++)
        {
            buffer[j] = ' ';
        }

        return line.Length;
    }

    private static int BlankQuotedString(string line, char[] buffer, int start, bool verbatim)
    {
        var i = start + 1;
        while (i < line.Length)
        {
            if (!verbatim && line[i] == '\\' && i + 1 < line.Length)
            {
                buffer[i] = ' ';
                buffer[i + 1] = ' ';
                i += 2;
                continue;
            }

            if (verbatim && line[i] == '"' && i + 1 < line.Length && line[i + 1] == '"')
            {
                buffer[i] = ' ';
                buffer[i + 1] = ' ';
                i += 2;
                continue;
            }

            if (line[i] == '"')
            {
                for (var j = start; j <= i; j++)
                {
                    buffer[j] = ' ';
                }

                return i + 1;
            }

            buffer[i] = ' ';
            i++;
        }

        for (var j = start; j < line.Length; j++)
        {
            buffer[j] = ' ';
        }

        return line.Length;
    }

    private static int BlankRawString(string line, char[] buffer, int start, int run)
    {
        var i = start + run;
        while (i < line.Length)
        {
            var count = 0;
            while (i + count < line.Length && line[i + count] == '"')
            {
                count++;
            }

            if (count >= run)
            {
                for (var j = start; j < i + count; j++)
                {
                    buffer[j] = ' ';
                }

                return i + count;
            }

            if (count > 0)
            {
                for (var j = 0; j < count; j++)
                {
                    buffer[i + j] = ' ';
                }

                i += count;
                continue;
            }

            buffer[i] = ' ';
            i++;
        }

        for (var j = start; j < line.Length; j++)
        {
            buffer[j] = ' ';
        }

        return line.Length;
    }
}
