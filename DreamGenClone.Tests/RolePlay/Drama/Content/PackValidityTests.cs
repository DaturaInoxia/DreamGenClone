using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// T-S2-25: the committed content pack must be internally consistent. Every entry file re-parses to the same entry the
/// manifest describes, its payload passes <see cref="PayloadSchemaValidator"/>, and every entry carries provenance. The
/// pack is a deliverable (the seeder reads it), so a broken pack must fail the default suite rather than a runtime.
/// </summary>
public sealed class PackValidityTests
{
    private const string PackRelativePath = "content/drama";

    [Fact]
    public void Pack_ManifestAndEntryFiles_Agree()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var manifestPath = Path.Combine(packDir, "pack.json");
        Assert.True(File.Exists(manifestPath), $"The content pack is missing: {manifestPath}");

        var manifest = ContentPackFormat.ReadManifest(File.ReadAllText(manifestPath));
        Assert.False(string.IsNullOrWhiteSpace(manifest.PackId));
        Assert.False(string.IsNullOrWhiteSpace(manifest.PackVersion));

        var files = Directory
            .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(manifest.EntryCount, files.Count);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var entry = ContentPackFormat.ReadEntry(text);

            // The file round-trips: re-serializing the parsed entry reproduces the file text (R-5).
            Assert.Equal(
                ContentPackFormat.WriteEntry(entry).Replace("\r\n", "\n", StringComparison.Ordinal),
                text.Replace("\r\n", "\n", StringComparison.Ordinal));

            // The entry is schema-valid for its kind.
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);

            // Provenance is mandatory: an entry with no source cannot be reviewed.
            Assert.False(
                string.IsNullOrWhiteSpace(entry.SourceJson),
                $"Entry {entry.Kind}/{entry.EntryId} has no provenance.");

            // The file lives under its kind directory and is named by its entry id.
            var expected = Path.Combine(packDir, entry.Kind, entry.EntryId + ".md");
            Assert.Equal(Path.GetFullPath(expected), Path.GetFullPath(file), ignoreCase: true);
        }
    }

    [Fact]
    public void Pack_VerifierPolicy_HasAnExplicitPolicyForEveryVerificationClass()
    {
        // D-394: the engine names every VerificationClass and refuses to run a class with no policy. The pack must
        // configure all of them; Staging, Continuity and ActDefining were added to the enum after the original ten.
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var entry = ContentPackFormat.ReadEntry(
            File.ReadAllText(Path.Combine(packDir, "VerifierPolicy", "verifier.default.md")));
        var policy = Assert.IsType<VerifierPolicy>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        foreach (var verificationClass in Enum.GetValues<VerificationClass>())
        {
            Assert.True(
                policy.PerClass.ContainsKey(verificationClass.ToString()),
                $"VerifierPolicy 'verifier.default' has no perClass policy for '{verificationClass}'.");
        }
    }

    [Fact]
    public void Pack_VerifierProseFirst_CarriesTheOneRoundBudgetAndTheAdvisoryFlags()
    {
        // GROK-PROSE-FIRST (2026-12-28): the Prose-first profile is authored content: one repair round after the
        // initial draft, and both advisory flags on. The default policy stays Strict (no proseFirst block).
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var entry = ContentPackFormat.ReadEntry(
            File.ReadAllText(Path.Combine(packDir, "VerifierPolicy", "verifier.prose-first.md")));
        var policy = Assert.IsType<VerifierPolicy>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Equal(1, policy.MaxRepairs);
        Assert.NotNull(policy.ProseFirst);
        Assert.True(policy.ProseFirst.AdvisoryReplay);
        Assert.True(policy.ProseFirst.AdvisoryRecap);
        Assert.NotNull(policy.ProseFirst.Narration);
        Assert.True(policy.ProseFirst.Narration.AllowParticipantInteriority);

        var defaultEntry = ContentPackFormat.ReadEntry(
            File.ReadAllText(Path.Combine(packDir, "VerifierPolicy", "verifier.default.md")));
        var defaultPolicy = Assert.IsType<VerifierPolicy>(
            PayloadSchemaValidator.Validate(defaultEntry.Kind, defaultEntry.EntryId, defaultEntry.PayloadJson));
        Assert.Null(defaultPolicy.ProseFirst);
    }

    [Fact]
    public void Pack_EngineSpeech_CarriesTheAuthoredFacadeValues()
    {
        // D-568: the pack's engine entry authors the four facade-voice speech values; a regenerated pack that omits
        // them fails the validators, so the pack itself must carry the authored values.
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var entry = ContentPackFormat.ReadEntry(
            File.ReadAllText(Path.Combine(packDir, "EngineSettings", "engine.md")));
        var payload = Assert.IsType<EngineSettings>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        var speech = Assert.IsType<SpeechSettings>(payload.Speech);
        Assert.Equal(1, speech.FacadeConversationCeiling);
        Assert.Equal(2, speech.FacadeWhisperCeiling);
        Assert.Equal(2, speech.FacadeWhisperAmount);
        Assert.Equal(2, speech.FacadeNonSpokenIntensity);
    }

    [Fact]
    public void Pack_HusbandHearsSomething_DoesNotRenderOffRoomWife()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var entry = ContentPackFormat.ReadEntry(
            File.ReadAllText(Path.Combine(packDir, "Storylet", "husband.hears-something.md")));
        var storylet = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        var husband = Assert.Single(storylet.Roles, role => role.Name == "husband");
        var wife = Assert.Single(storylet.Roles, role => role.Name == "wife");
        Assert.True(husband.Renders);
        Assert.False(wife.Renders);
    }

    [Fact]
    public void ActStoryletDescriptions_NameTheirActualIntimacyStepCode()
    {
        // B.2 (2026-12-16): the act storylets' generated descriptions said "intimacy-step code 1c" for every act while
        // their payloads wrote 1a/1b/1g/3b/... . The payload is the source of truth; the description must name the act's
        // own rung, not the kiss's. Variants name it as "rung code <code>"; base acts as "`intimacy-step` code `<code>`".
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var files = Directory
            .EnumerateFiles(Path.Combine(packDir, "Storylet"), "act.*.md", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            var codes = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var effect in payload.Effects)
            {
                var match = Regex.Match(effect, @"code:\s*'([^']+)'");
                if (match.Success)
                {
                    codes.Add(match.Groups[1].Value);
                }
            }

            foreach (var check in payload.Checks)
            {
                foreach (var outcome in check.Outcomes)
                {
                    foreach (var effect in outcome.Effects)
                    {
                        var match = Regex.Match(effect, @"code:\s*'([^']+)'");
                        if (match.Success)
                        {
                            codes.Add(match.Groups[1].Value);
                        }
                    }
                }
            }

            if (codes.Count == 0)
            {
                continue;
            }

            var description = Regex.Match(
                entry.Description,
                @"(?:rung code |code `)([^`\s.,]+)");
            Assert.True(
                description.Success,
                $"Act storylet '{entry.EntryId}' has no rung code in its description.");
            Assert.Equal(
                string.Join(",", codes),
                description.Groups[1].Value);
        }
    }

    [Fact]
    public void HandBrushActs_AreTheWifeTouchingTheMan()
    {
        // D-405 (harness ab2-01 step 6): the hand-brush storylets are wife-initiated (she brushes past him), and their
        // mechanics/response say she touches him. The generated mustInclude/betrayalWhat said the opposite ("his palm on
        // her shoulder", "his hand on her arm"), so the writer staged the man touching her and the ActDefining check
        // failed. The contract and the fact must tell the same direction.
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var files = Directory
            .EnumerateFiles(Path.Combine(packDir, "Storylet"), "act.hand-brush*.md", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            if (payload.Initiator.Role == "wife")
            {
                Assert.Equal("her hand on his arm", payload.BetrayalWhat);
                Assert.Contains("her fingertips along his forearm", payload.Contract.MustInclude[0]);
                Assert.DoesNotContain("his palm on her shoulder", payload.Contract.MustInclude[0]);
                Assert.Contains("when she has moved past him", payload.Mechanics?.StopHint);
            }
            else
            {
                // D-468 (D-405): the other-man-initiated counterpart belongs to him; his hand brushes her, not hers
                // on him, and the target is the wife.
                Assert.Equal("other", payload.Initiator.Role);
                Assert.Contains("his fingertips along her forearm", payload.Contract.MustInclude[0]);
                Assert.DoesNotContain("her fingertips along his forearm", payload.Contract.MustInclude[0]);
                Assert.Contains("when he has moved past her", payload.Mechanics?.StopHint);
            }
        }
    }

    [Fact]
    public void Pack_ManifestHash_MatchesTheEntryPayloads()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var manifest = ContentPackFormat.ReadManifest(File.ReadAllText(Path.Combine(packDir, "pack.json")));

        var payloadHashes = Directory
            .EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
            .Select(file => ContentPackFormat.Sha256Hex(
                ContentPackFormat.ReadEntry(File.ReadAllText(file)).PayloadJson));

        Assert.Equal(manifest.PackHash, ContentPackFormat.ComputePackHash(payloadHashes));
    }

    [Fact]
    public void Pack_CharacterInitiatedStorylets_HaveAgendaTags()
    {
        var storyletDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath, "Storylet");
        var files = Directory.EnumerateFiles(storyletDir, "*.md").ToList();
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<Storylet>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            if (payload.Initiator.Role is not null)
            {
                Assert.True(
                    payload.Tags.Any(tag => tag.StartsWith("agenda:", StringComparison.Ordinal)),
                    $"Character-initiated storylet '{entry.EntryId}' has no agenda tag.");
            }
        }
    }

    [Theory]
    [InlineData("group.invite-join", "agenda:intimacy")]
    [InlineData("om.ask-to-join", "agenda:pursue")]
    [InlineData("group.leave-early", "agenda:back-off")]
    public void ParticipantStorylet_HasItsApprovedAgenda(string entryId, string agenda)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath, "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Contains(agenda, payload.Tags);
    }

    [Fact]
    public void Pack_HasDistinctEntryIdsPerKind()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var files = Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories).ToList();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            Assert.True(
                seen.Add(entry.Kind + "/" + entry.EntryId),
                $"Duplicate content pack entry: {entry.Kind}/{entry.EntryId}.");
        }
    }

    [Fact]
    public void Pack_Provenance_NamesASourceForEveryEntry()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            using var document = JsonDocument.Parse(entry.SourceJson);
            Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
            Assert.True(
                document.RootElement.GetArrayLength() > 0,
                $"Entry {entry.Kind}/{entry.EntryId} has an empty provenance list.");
        }
    }

    /// <summary>
    /// D-152 (2026-12-01): a storylet may read only the roles it declares. The selector binds exactly the declared roles
    /// and evaluates the CEL under those bindings, so an expression that names an undeclared role is not "ineligible" —
    /// it throws <c>DRAMA-CEL-003 unknown binding</c> and kills the step. Measured on session <c>882f9755</c> step 4:
    /// <c>group.husband-joins</c> declares wife/other/husband but its interest read <c>agent(other2)</c>, which a party
    /// with a single other man can never bind. This is a STATIC rule over the pack: a storylet that does not declare a
    /// slot must not name it, so a one-suitor cast can play every beat whose roles it can fill.
    /// </summary>
    [Fact]
    public void Pack_StoryletExpressions_NameOnlyTheRolesTheStoryletDeclares()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);
        var storylets = new List<(string File, Storylet Payload)>();
        var roleNames = new SortedSet<string>(StringComparer.Ordinal) { "wife", "husband" };
        for (var pool = 1; pool <= 6; pool++)
        {
            foreach (var slot in DramaRoles.PoolSlots(pool))
            {
                roleNames.Add(slot);
            }
        }

        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, CatalogKinds.Storylet, StringComparison.Ordinal))
            {
                continue;
            }

            var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            storylets.Add((Path.GetFileName(file), payload));
            foreach (var role in payload.Roles)
            {
                roleNames.Add(role.Name);
            }
        }

        Assert.NotEmpty(storylets);

        foreach (var (file, payload) in storylets)
        {
            var declared = new HashSet<string>(payload.Roles.Select(role => role.Name), StringComparer.Ordinal);
            var expressions = CelFields(payload);
            foreach (var roleName in roleNames)
            {
                if (declared.Contains(roleName))
                {
                    continue;
                }

                var reference = new Regex(@"\b" + Regex.Escape(roleName) + @"\b", RegexOptions.CultureInvariant);
                foreach (var (field, text) in expressions)
                {
                    Assert.False(
                        reference.IsMatch(text),
                        $"{file}: field '{field}' reads role '{roleName}' but the storylet does not declare it "
                        + $"(declared: {string.Join(", ", declared)}). A binding the beat does not bind is "
                        + "DRAMA-CEL-003 at selection, not ineligibility.");
                }
            }

            foreach (var check in payload.Checks)
            {
                Assert.True(
                    declared.Contains(check.SubjectRole),
                    $"{file}: check '{check.Id}' has subjectRole '{check.SubjectRole}', which the storylet does not "
                    + $"declare (declared: {string.Join(", ", declared)}).");
            }
        }
    }

    /// <summary>
    /// D-154 (2026-12-01): a claim beat may not re-ask a question the night has already answered. Measured: session
    /// `882f9755` step 6 - the journal held `accepted` (stag.propose/stag.ask-her) and the `husband-allows` milestone,
    /// yet `om.claim` planned "The choice she makes is to REFUSE" and wrote the opposite of the arrangement onto the
    /// page. Both decision beats now carry stag.propose's one-shot gate, and `om.claim` declares the husband its own
    /// description pushes (non-rendering: the beat's positions stay the other man and the wife).
    /// </summary>
    [Fact]
    public void Pack_ClaimBeats_RetireOnceTheArrangementIsAccepted()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), PackRelativePath);

        foreach (var entryId in new[] { "om.claim", "om.claim.tender", "claim.test-him" })
        {
            var text = File.ReadAllText(Path.Combine(packDir, "Storylet", entryId + ".md"));
            var entry = ContentPackFormat.ReadEntry(text);
            var payload = (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);

            Assert.Contains(
                "not exists(fact('accepted', {a: husband, b: wife}))",
                payload.Preconditions,
                StringComparison.Ordinal);
        }

        // EROTIC-ARC PHASE 3: the tender claim is a claim beat with its own id, so it re-declares the gate itself and must
        // also bind the husband the gate names (non-rendering, the om.claim shape).
        foreach (var entryId in new[] { "om.claim", "om.claim.tender" })
        {
            var claim = (Storylet)PayloadSchemaValidator.Validate(
                CatalogKinds.Storylet,
                entryId,
                ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(packDir, "Storylet", entryId + ".md"))).PayloadJson);
            var husband = Assert.Single(claim.Roles, role => role.Name == "husband");
            Assert.False(husband.Renders, "the husband is bound for the gate and the placement, not rendered as a position");
        }
    }

    /// <summary>Every CEL string a storylet carries, with the field path a failure can name.</summary>
    private static IReadOnlyList<(string Field, string Text)> CelFields(Storylet payload)
    {
        var fields = new List<(string Field, string Text)>
        {
            ("preconditions", payload.Preconditions),
            ("interest", payload.Interest),
        };

        for (var i = 0; i < payload.Roles.Count; i++)
        {
            fields.Add(($"roles[{i}].eligibility", payload.Roles[i].Eligibility));
        }

        if (payload.Intention is not null)
        {
            fields.Add(("intention.predicate", payload.Intention.Predicate));
            fields.Add(("intention.strength", payload.Intention.Strength));
        }

        for (var i = 0; i < payload.Checks.Count; i++)
        {
            var check = payload.Checks[i];
            fields.Add(($"checks[{i}].propensity", check.Propensity));
            for (var j = 0; j < check.Outcomes.Count; j++)
            {
                foreach (var effect in check.Outcomes[j].Effects)
                {
                    fields.Add(($"checks[{i}].outcomes[{j}].effects", effect));
                }
            }
        }

        return fields;
    }
}
