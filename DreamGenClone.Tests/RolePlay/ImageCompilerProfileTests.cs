using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-135 B135-001/002 — the per-checkpoint compiler profile store.
///
/// <para>
/// Two things are being pinned here. First, the validation contract: a profile with an uncited negative, an
/// impossible family/dialect pair, an unknown pose capability or an inconsistent budget is REFUSED, never repaired.
/// Second, the seed's coverage and its negative posture at the data level, because "negatives keep coming back" is
/// the recurring defect this store is meant to end.
/// </para>
/// </summary>
public sealed class ImageCompilerProfileTests
{
    /// <summary>
    /// The checkpoint identifiers actually registered in Model Manager, verified against the dev DB on 2026-09-29.
    /// If a seed row is dropped, the checkpoint it covered becomes un-compilable, so this is a regression guard
    /// rather than a snapshot: adding a model does not fail it, losing a profile does.
    /// </summary>
    private static readonly string[] RegisteredImageCheckpoints =
    [
        "ponyRealism_V23ULTRA.safetensors",
        "ponyDiffusionV6XL_v6.safetensors",
        "bigLust_v16.safetensors",
        "juggernautXL_ragnarok.safetensors",
        "flux1-dev-fp8.safetensors",
        "qwen_image_2.1_int8_convrot.safetensors",
        "noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors",
        // The 2026-11 acquisitions: the anime line of the same Noct Q family and ChatR Labs' unified
        // generation+editing merge. Both are DiT-only swaps behind the shared Qwen-Image-2.1 graph.
        "NoctQA_V1_int8_convrot.safetensors",
        "qwen-image-2.1-step90000-INT8-ConvRot-comfy.safetensors",
        "krea2_turbo_fp8_scaled.safetensors",
        "black-forest-labs/FLUX.2-pro",
        "ByteDance-Seed/Seedream-4.0",
        "black-forest-labs/FLUX.1.1-pro",
        "google/flash-image-3.1",
        "Qwen/Qwen-Image-2.0-Pro",
        "google/imagen-4.0-preview",
        "openai/gpt-image-2",
    ];

    private static string NewDbPath() => Path.Combine(Path.GetTempPath(), $"b135-profile-{Guid.NewGuid():N}.db");

    private static ImageCompilerProfileRepository NewRepository(string dbPath) =>
        new(Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" }));

    private static ImageCompilerProfile ValidProfile() => new()
    {
        Id = "profile-test",
        CheckpointIdentifier = "test-checkpoint.safetensors",
        DisplayName = "Test checkpoint",
        Family = SceneImageModelFamily.Sdxl,
        PromptDialect = SceneImagePromptDialect.SdxlNaturalLanguage,
        MinChars = 100,
        MaxChars = 600,
        MaxTokens = 75,
        PoseInText = ImagePoseInText.Forbidden,
        Negative = string.Empty,
        SettingsEnvelopeJson = "{}",
        SystemPrompt = SceneImageCompilerSystemPrompts.NaturalLanguageBeat,
        ResearchSource = "test",
    };

    // ---- the validation contract -------------------------------------------------------------------------

    [Fact]
    public void Validate_AnUncitedNegative_IsRefused()
    {
        var profile = ValidProfile();
        profile.Negative = "lowres, bad anatomy";

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("no source", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_ACitedNegative_IsAccepted()
    {
        var profile = ValidProfile();
        profile.Family = SceneImageModelFamily.Pony;
        profile.PromptDialect = SceneImagePromptDialect.PonyV6Tags;
        profile.Negative = "lowres, bad anatomy";
        profile.NegativeSource = "pony-v6-prompting.instructions.md rules 8-9";

        ImageCompilerProfileValidation.Validate(profile);
    }

    [Fact]
    public void Validate_AnIncompatibleFamilyAndDialect_IsRefused()
    {
        var profile = ValidProfile();
        profile.Family = SceneImageModelFamily.Pony;
        profile.PromptDialect = SceneImagePromptDialect.SdxlNaturalLanguage;

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("not a valid combination", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_AnUnknownPoseCapability_IsRefused()
    {
        var profile = ValidProfile();
        profile.PoseInText = ImagePoseInText.Unknown;

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("pose", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_AnInconsistentBudget_IsRefused()
    {
        var profile = ValidProfile();
        profile.MinChars = 600;
        profile.MaxChars = 600;

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("character budget", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_AMissingCheckpoint_IsRefused()
    {
        var profile = ValidProfile();
        profile.CheckpointIdentifier = "  ";

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("checkpoint", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validate_ANonArrayForbiddenList_IsRefused()
    {
        var profile = ValidProfile();
        profile.ForbiddenTokensJson = """{"not":"an array"}""";

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("ForbiddenTokensJson", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---- the seeded store ---------------------------------------------------------------------------------

    [Fact]
    public async Task Seed_ResolvesEveryRegisteredImageCheckpoint()
    {
        var repository = NewRepository(NewDbPath());

        foreach (var checkpoint in RegisteredImageCheckpoints)
        {
            var profile = await repository.FindByCheckpointAsync(checkpoint);
            Assert.True(profile is not null, $"No compiler profile was seeded for checkpoint '{checkpoint}'.");
        }
    }

    [Fact]
    public async Task FindByCheckpoint_IsCaseInsensitive_AndReturnsNullWhenUnknown()
    {
        var repository = NewRepository(NewDbPath());

        var found = await repository.FindByCheckpointAsync("BIGLUST_V16.SAFETENSORS");
        Assert.NotNull(found);
        Assert.Equal("BigLust v1.6", found!.DisplayName);

        // The store does not invent a profile; the CALLER fails fast naming the checkpoint.
        Assert.Null(await repository.FindByCheckpointAsync("not-a-real-checkpoint.safetensors"));
    }

    /// <summary>
    /// B-137: Krea 2 has its OWN compiler text, not the shared natural-language one.
    ///
    /// <para>
    /// The SDXL-family text tells the model to LEAD WITH FRAMING and permits a body-part vocabulary, and both are
    /// measured DEFECTS on this checkpoint (an explicit framing demand never once worked across the 59-cell matrix, and
    /// a body noun-list returns a torso crop with the head gone). A profile falling back to that text would compile
    /// prompts that are wrong in a way nothing downstream can detect - the image still renders, it is just not the
    /// render that was asked for.
    /// </para>
    /// </summary>
    [Fact]
    public async Task AKrea2ProfileIsNotGivenTheSharedNaturalLanguageText()
    {
        var repository = NewRepository(NewDbPath());

        var krea2 = await repository.FindByCheckpointAsync("krea2_turbo_fp8_scaled.safetensors");

        Assert.NotNull(krea2);
        Assert.Equal(SceneImageModelFamily.Krea2, krea2!.Family);
        Assert.Equal(SceneImagePromptDialect.Krea2NaturalLanguage, krea2.PromptDialect);
        Assert.Equal(SceneImageCompilerSystemPrompts.Krea2Beat, krea2.SystemPrompt);
        Assert.NotEqual(SceneImageCompilerSystemPrompts.NaturalLanguageBeat, krea2.SystemPrompt);

        // Krea-2 Turbo takes NO negative text at all: its graph feeds the sampler a ConditioningZeroOut of the
        // POSITIVE, so an empty negative here is the architecture rather than a style choice.
        Assert.Equal(string.Empty, krea2.Negative);

        // The three measured prompt traps are declared on the row, so it documents WHY a later edit must not undo
        // them (they are category names, not patterns - the evaluator reports them rather than matching them).
        Assert.Contains("framing-demand", krea2.ForbiddenTokensJson, StringComparison.Ordinal);
        Assert.Contains("body-noun-list", krea2.ForbiddenTokensJson, StringComparison.Ordinal);
        Assert.Contains("face-facing-clause", krea2.ForbiddenTokensJson, StringComparison.Ordinal);
        Assert.Contains("photographic-treatment", krea2.RequiredComponentsJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Seed_KeepsOneProfilePerCheckpoint_EvenWhenTwoModelsShareIt()    {
        var repository = NewRepository(NewDbPath());

        var profiles = await repository.ListAsync();
        var bigLust = profiles.Where(p => string.Equals(p.CheckpointIdentifier, "bigLust_v16.safetensors", StringComparison.OrdinalIgnoreCase)).ToList();

        // BigLust is registered twice (local ComfyUI + serverless) against one checkpoint, so one profile serves both.
        Assert.Single(bigLust);
    }

    [Fact]
    public async Task Seed_GivesEveryProfilesItsFamilysResearchedCompilerText()
    {
        // B-135 B135-008. The compiler instructions live in ONE place (SceneImageCompilerSystemPrompts, which the prompt
        // builders also read), and each row carries its own copy so a render never looks instructions up from anywhere
        // but the checkpoint it is about. This asserts the copy is the researched text - not a paraphrase, and not empty.
        var repository = NewRepository(NewDbPath());

        var profiles = await repository.ListAsync();

        Assert.NotEmpty(profiles);
        Assert.All(profiles, profile =>
            Assert.Equal(
                SceneImageCompilerSystemPrompts.For(profile.Family, canonical: false),
                profile.SystemPrompt));
    }

    [Fact]
    public void APonyProfileIsNotGivenTheNaturalLanguageText()
    {
        // The dialect is not cosmetic: handing Pony the natural-language instructions would ask a tag model for prose,
        // and handing an SDXL checkpoint the tag text would do the reverse. Asserting they differ is what stops a future
        // refactor from collapsing the two into one "shared" text.
        Assert.NotEqual(
            SceneImageCompilerSystemPrompts.NaturalLanguageBeat,
            SceneImageCompilerSystemPrompts.For(SceneImageModelFamily.Pony, canonical: false));
        Assert.Contains(
            SceneImageCompilerSystemPrompts.PonyQualityTags,
            SceneImageCompilerSystemPrompts.For(SceneImageModelFamily.Pony, canonical: false),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownFamilyHasNoCompilerTextRatherThanASharedOne()
    {
        // Fails fast by name. A family with no researched instructions cannot be compiled for, and quietly handing it
        // another family's text is how a prompt ends up in a language its model ignores.
        var error = Assert.Throws<InvalidOperationException>(
            () => SceneImageCompilerSystemPrompts.For(SceneImageModelFamily.Unknown, canonical: false));

        Assert.Contains("Unknown", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AProfileWithNoCompilerInstructionsIsRefused()
    {
        var profile = ValidProfile();
        profile.SystemPrompt = "   ";

        var error = Assert.Throws<InvalidOperationException>(() => ImageCompilerProfileValidation.Validate(profile));

        Assert.Contains("compiler instructions", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Seed_DeclaresNoNegativeOutsideTheCitedPonyRows()
    {
        var repository = NewRepository(NewDbPath());

        var profiles = await repository.ListAsync();
        var withNegative = profiles.Where(p => !string.IsNullOrWhiteSpace(p.Negative)).ToList();

        Assert.NotEmpty(withNegative);
        Assert.All(withNegative, profile =>
        {
            Assert.Equal(SceneImageModelFamily.Pony, profile.Family);
            Assert.False(string.IsNullOrWhiteSpace(profile.NegativeSource),
                $"Profile '{profile.CheckpointIdentifier}' declares a negative with no citation.");
        });

        // Every non-Pony checkpoint resolves to an empty negative — the posture the 2026-09-08 research established,
        // now enforced as data rather than as scattered constants.
        Assert.All(
            profiles.Where(p => p.Family != SceneImageModelFamily.Pony),
            profile => Assert.Equal(string.Empty, profile.Negative));
    }

    [Fact]
    public async Task Seed_RefusesTheSdxlFamilyComplexPoseInText()
    {
        var repository = NewRepository(NewDbPath());

        var bigLust = await repository.FindByCheckpointAsync("bigLust_v16.safetensors");
        var juggernaut = await repository.FindByCheckpointAsync("juggernautXL_ragnarok.safetensors");
        var qwen = await repository.FindByCheckpointAsync("qwen_image_2.1_int8_convrot.safetensors");

        Assert.Equal(ImagePoseInText.Forbidden, bigLust!.PoseInText);
        Assert.Equal(ImagePoseInText.Forbidden, juggernaut!.PoseInText);
        Assert.Equal(ImagePoseInText.Full, qwen!.PoseInText);
    }

    [Fact]
    public async Task Seed_GivesQwenALongerBudgetThanTheSdxlFamily()
    {
        var repository = NewRepository(NewDbPath());

        var bigLust = await repository.FindByCheckpointAsync("bigLust_v16.safetensors");
        var qwen = await repository.FindByCheckpointAsync("qwen_image_2.1_int8_convrot.safetensors");

        Assert.True(qwen!.MaxChars > bigLust!.MaxChars,
            "Qwen-Image-2.1 must carry a larger prompt budget than the SDXL-family checkpoints.");
    }

    [Fact]
    public async Task Seed_CoversTheNoctQDerivativeAsItsOwnCheckpointRow()
    {
        // The Noct Q Uncensored build is registered against its OWN ModelIdentifier. Resolution is keyed on the
        // checkpoint, so without this row every compile and render of that model is refused by name - the family is
        // not consulted, deliberately.
        var repository = NewRepository(NewDbPath());

        var noctQ = await repository.FindByCheckpointAsync("noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors");

        Assert.NotNull(noctQ);
        Assert.Equal(SceneImageModelFamily.QwenImage21, noctQ!.Family);
        Assert.Equal(SceneImagePromptDialect.NaturalLanguage, noctQ.PromptDialect);
        Assert.Equal(ImagePoseInText.Full, noctQ.PoseInText);
        Assert.Equal(SceneImageCompilerSystemPrompts.Qwen21Beat, noctQ.SystemPrompt);
        Assert.Equal(string.Empty, noctQ.Negative);
        Assert.False(string.IsNullOrWhiteSpace(noctQ.ResearchSource));

        // The identifier is handed to UNETLoader verbatim, so it must be the real checkpoint FILENAME - the render
        // path refuses an identifier that is not one, and the profile key has to match that same name.
        Assert.EndsWith(".safetensors", noctQ.CheckpointIdentifier, StringComparison.OrdinalIgnoreCase);

        // Same long-form prompt budget as the base Qwen-Image-2.1 row: a derivative that swaps weights does not
        // change the architecture's prompt budget. The ENVELOPE is different on purpose - this build's author states
        // cfg 3, where the base row's cfg 1 would leave the negative branch inert.
        var baseQwen = await repository.FindByCheckpointAsync("qwen_image_2.1_int8_convrot.safetensors");
        Assert.Equal(baseQwen!.MinChars, noctQ.MinChars);
        Assert.Equal(baseQwen.MaxChars, noctQ.MaxChars);
        Assert.Equal(baseQwen.MaxTokens, noctQ.MaxTokens);
        Assert.Contains("\"cfg\":3.0", noctQ.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.NotEqual(baseQwen.SettingsEnvelopeJson, noctQ.SettingsEnvelopeJson);
    }

    [Fact]
    public async Task Seed_CoversTheNovember2026UncensoredCheckpoints()
    {
        // Both rows are DiT-only swaps that run the SAME Qwen-Image-2.1 graph, so a profile must exist per
        // FILENAME: resolution is keyed on the checkpoint, never on the family, and a derivative without its own
        // row is refused by name at compile time.
        var repository = NewRepository(NewDbPath());
        var baseQwen = await repository.FindByCheckpointAsync("qwen_image_2.1_int8_convrot.safetensors");

        var anime = await repository.FindByCheckpointAsync("NoctQA_V1_int8_convrot.safetensors");
        Assert.NotNull(anime);
        Assert.Equal(SceneImageModelFamily.QwenImage21, anime!.Family);
        Assert.Equal(SceneImagePromptDialect.NaturalLanguage, anime.PromptDialect);
        Assert.Equal(ImagePoseInText.Full, anime.PoseInText);
        Assert.Equal(SceneImageCompilerSystemPrompts.Qwen21Beat, anime.SystemPrompt);
        // The author's envelope: 25 / cfg 3 / euler / simple. cfg 3 (not the base row's cfg 1) is what makes the
        // negative branch live on this build.
        Assert.Contains("\"steps\":25", anime.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.Contains("\"cfg\":3.0", anime.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.Contains("euler", anime.SettingsEnvelopeJson, StringComparison.Ordinal);
        // The card's measured prompt trap: without the word "anime" this checkpoint renders a PHOTO. The
        // requirement is declared on the row so it is not lost; the render path does not enforce it yet.
        Assert.Contains("anime-illustration-opening", anime.RequiredComponentsJson, StringComparison.Ordinal);
        Assert.EndsWith(".safetensors", anime.CheckpointIdentifier, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("NoctQ Anime", anime.ResearchSource, StringComparison.OrdinalIgnoreCase);

        // Same prompt budget as the base row: a derivative that swaps weights does not change the architecture's
        // budget, and a different floor would make the anchored contract unsatisfiable on this checkpoint only.
        Assert.Equal(baseQwen!.MinChars, anime.MinChars);
        Assert.Equal(baseQwen.MaxChars, anime.MaxChars);
        Assert.Equal(baseQwen.MaxTokens, anime.MaxTokens);

        var omni = await repository.FindByCheckpointAsync("qwen-image-2.1-step90000-INT8-ConvRot-comfy.safetensors");
        Assert.NotNull(omni);
        Assert.Equal(SceneImageModelFamily.QwenImage21, omni!.Family);
        Assert.Equal(SceneImagePromptDialect.NaturalLanguage, omni.PromptDialect);
        Assert.Equal(ImagePoseInText.Full, omni.PoseInText);
        // 30 steps at cfg 3.0 on er_sde/beta: the plain row's REFERENCE envelope, adopted on 2026-11-16 after a
        // same-seed A/B showed the author's 35 / cfg 5.0 / simple discarded the identity references. The row is
        // therefore NOT a copy of the card's inference grid, and this assertion is what stops a future "restore the
        // author's settings" edit from silently re-breaking identity.
        Assert.Contains("\"steps\":30", omni.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.Contains("\"cfg\":3.0", omni.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.Contains("er_sde", omni.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.Contains("beta", omni.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"cfg\":5", omni.SettingsEnvelopeJson, StringComparison.Ordinal);
        Assert.Equal(baseQwen.MaxChars, omni.MaxChars);
        Assert.EndsWith(".safetensors", omni.CheckpointIdentifier, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ChatR Labs", omni.ResearchSource, StringComparison.Ordinal);
        // The card's benchmark, recorded so the row cannot later be sold to an operator as an anatomy fix: it
        // trades anatomy for prompt adherence.
        Assert.Contains("70.3 -> 69.4", omni.ResearchSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Seed_IsIdempotent_AndNeverRevertsAnEditedRow()
    {
        var dbPath = NewDbPath();
        var first = NewRepository(dbPath);

        var edited = await first.FindByCheckpointAsync("bigLust_v16.safetensors");
        Assert.NotNull(edited);
        edited!.MaxChars = 4210;
        edited.Negative = string.Empty;
        edited.ResearchSource = "edited by the operator";
        await first.UpsertAsync(edited);

        // A second repository over the same database opens and re-runs the seed.
        var second = NewRepository(dbPath);
        var reloaded = await second.FindByCheckpointAsync("bigLust_v16.safetensors");

        Assert.Equal(4210, reloaded!.MaxChars);
        Assert.Equal("edited by the operator", reloaded.ResearchSource);
    }

    [Fact]
    public async Task Upsert_RefusesAnInvalidProfileWithoutWriting()
    {
        var dbPath = NewDbPath();
        var repository = NewRepository(dbPath);

        var profile = await repository.FindByCheckpointAsync("bigLust_v16.safetensors");
        profile!.Negative = "deformed, bad anatomy";

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.UpsertAsync(profile));

        var reloaded = await NewRepository(dbPath).FindByCheckpointAsync("bigLust_v16.safetensors");
        Assert.Equal(string.Empty, reloaded!.Negative);
    }

    [Fact]
    public async Task Repository_RequiresACheckpointIdentifier()
    {
        var repository = NewRepository(NewDbPath());

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.FindByCheckpointAsync("   "));
    }
}
