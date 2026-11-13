using System.Text;
using System.Text.Json;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Pony/ComfyUI scene-image prompt builder. Implements the deterministic beat projection
/// (<see cref="IPonySceneImagePromptBuilder"/>) and retains the legacy LLM-driven
/// pre-processor path (<see cref="ISceneImageLLMPromptBuilder"/>) so a single concrete builder can
/// serve both the Pony(ComfyUI) deterministic path and the LLM-era path.
/// </summary>
public sealed class PonySceneImagePromptBuilder : IPonySceneImagePromptBuilder, ISceneImageLLMPromptBuilder
{
    public const int InputExcerptMaxChars = 1200;
    public const int OutputPromptMaxChars = 2000;
    public const int CharacterAppearanceDescriptionMaxChars = 240;

    /// <summary>
    /// Pony-style quality tags. The FULL string is required — Pony V6 learned the whole long string
    /// as the quality signal; the short `score_9` form is documented as "much weaker" and yields
    /// low-quality/deformed output. The `rating_*` tag is appended separately, chosen from the
    /// depicted scene content by the pre-processor.
    /// </summary>
    public const string PonyQualityTags = SceneImageCompilerSystemPrompts.PonyQualityTags;

    public (string SystemPrompt, string UserPrompt) BuildMessages(
        CompiledMediaBrief brief,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? refineInstruction)
        => BuildMessages(brief, pov, settings, resolvedPolicy, refineInstruction, null);

    /// <summary>
    /// Canonical composition-path variant that also receives the scenario characters so each
    /// depicted character's fixed physical appearance (age, height, body type, iris colour, figure)
    /// reaches the Pony pre-processor as a labelled per-character block. Without this the compiled
    /// brief carries no physical attributes and the Pony prompt would lose per-character likeness.
    /// Mirrors the SDXL canonical overload (see <see cref="CanonicalCharacterAppearance"/>).
    ///
    /// <para>
    /// It also carries the two halves of prompt adaptation the SDXL path already carries: the USER REMOVALS notice
    /// and the reference-role clause naming each reference image. A family that omits them re-derives elements an
    /// override removed and averages N unlabelled references together, which is a defect of that family rather than a
    /// difference between families.
    /// </para>
    /// </summary>
    public (string SystemPrompt, string UserPrompt) BuildMessages(
        CompiledMediaBrief brief,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? refineInstruction,
        IReadOnlyList<Character>? characters,
        IReadOnlyDictionary<string, string>? appearanceOverrides = null,
        IReadOnlyDictionary<string, string>? canonicalAppearance = null,
        ScenePromptOverrides? effectiveOverrides = null,
        IReadOnlyList<ReferenceApplicationSelection>? referenceBindings = null,
        SceneImagePovProjection.Projection? povProjection = null,
        IReadOnlyDictionary<string, string>? appearanceElementOverrides = null)
    {
        ValidateCanonicalBrief(brief, pov);
        var systemPrompt = BuildCanonicalSystemPrompt() + NaturalLanguageSceneImagePromptBuilder.CanonicalAuthorityRules
            + SceneImagePovProjection.PovSystemRule(povProjection)
            + (povProjection?.SceneSuppliedByReference == true ? SceneImagePovProjection.ReferenceSuppliedRoomRule : string.Empty);
        var userPrompt = BuildCanonicalUserPrompt(brief, pov, settings, resolvedPolicy, refineInstruction, characters, appearanceOverrides, canonicalAppearance, effectiveOverrides, referenceBindings, povProjection, appearanceElementOverrides);
        return (systemPrompt, userPrompt);
    }

    public (string SystemPrompt, string UserPrompt) BuildMessages(
        RolePlaySession session,
        RolePlayInteraction interaction,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null)
    {
        return (
            BuildSystemPrompt(),
            BuildUserPrompt(session, interaction, scenarioState, settings, resolvedPolicy, scenarioState.CurrentPhase, excerptOverride, refineInstruction, characters, null, null));
    }

    /// <summary>
    /// Full-turn variant (CR-006 P2): builds the prompt from the whole turn so the Narrative
    /// (omniscient) interaction contributes setting/environment detail. The selected interaction
    /// remains the primary subject; the turn's other interactions are appended as context.
    /// </summary>
    public (string SystemPrompt, string UserPrompt) BuildMessages(
        RolePlaySession session,
        FullTurnContext fullTurn,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null,
        SceneImageBeat? selectedBeat = null,
        string? pov = null)
        => BuildMessages(
            session,
            fullTurn,
            scenarioState,
            settings,
            resolvedPolicy,
            scenarioState.CurrentPhase,
            excerptOverride,
            refineInstruction,
            characters,
            selectedBeat,
            pov);

    /// <summary>
    /// B-170 T-S2-42 / DATA-MODEL 9.3: the full-turn composition with the explicitness phase supplied by the
    /// engine-neutral <c>ISceneImageNarrativeContext</c> port.
    /// </summary>
    public (string SystemPrompt, string UserPrompt) BuildMessages(
        RolePlaySession session,
        FullTurnContext fullTurn,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        NarrativePhase explicitnessPhase,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null,
        SceneImageBeat? selectedBeat = null,
        string? pov = null)
    {
        var selected = fullTurn.SelectedInteraction;
        var baseUser = BuildUserPrompt(session, selected, scenarioState, settings, resolvedPolicy, explicitnessPhase, excerptOverride, refineInstruction, characters, selectedBeat, pov);

        // Append the full-turn context (sibling interactions + Narrative synthesis) so the
        // pre-processor has the complete scene, not just the selected actor's slice.
        var turnContext = BuildFullTurnContextBlock(fullTurn, selected);
        if (!string.IsNullOrWhiteSpace(turnContext))
        {
            baseUser += "\n" + turnContext;
        }

        if (selectedBeat is not null)
        {
            var renderBrief = SceneImageRenderBriefBuilder.Build(
                selectedBeat,
                pov ?? throw new InvalidOperationException("A POV is required with a selected beat."),
                settings,
                resolvedPolicy);
            baseUser += "\n" + renderBrief;
        }

        return (BuildSystemPrompt(), baseUser);
    }

    public SceneImagePreprocessorResult ParseOutput(string rawOutput)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            throw new InvalidOperationException("Scene image pre-processor returned empty output.");
        }

        var trimmed = rawOutput.Trim();
        string prompt;
        string excerpt = string.Empty;

        // Tolerate a JSON envelope { prompt, excerpt }; otherwise treat the whole output as the prompt.
        if (trimmed.StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("prompt", out var promptElement)
                    && promptElement.ValueKind == JsonValueKind.String)
                {
                    prompt = promptElement.GetString()?.Trim() ?? string.Empty;
                    if (doc.RootElement.TryGetProperty("excerpt", out var excerptElement)
                        && excerptElement.ValueKind == JsonValueKind.String)
                    {
                        excerpt = excerptElement.GetString()?.Trim() ?? string.Empty;
                    }
                }
                else
                {
                    prompt = trimmed;
                }
            }
            catch (JsonException)
            {
                prompt = trimmed;
            }
        }
        else
        {
            prompt = trimmed;
        }

        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new InvalidOperationException("Scene image pre-processor returned a prompt that is empty after parsing.");
        }

        prompt = SceneImagePromptRefusal.EnsureIsPrompt(prompt);

        // B-167: one paragraph, whatever line shape the model used. See the natural-language builder for the rule.
        prompt = NaturalLanguageSceneImagePromptBuilder.CollapseToSingleParagraph(prompt);

        if (prompt.Length > OutputPromptMaxChars)
        {
            throw new InvalidOperationException(
                $"Scene image pre-processor returned an overlong prompt ({prompt.Length} chars); cap is {OutputPromptMaxChars}.");
        }

        return new SceneImagePreprocessorResult(prompt, excerpt);
    }

    public string BuildDeterministicBeatPrompt(
        RolePlaySession session,
        SceneImageBeat beat,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        NarrativePhase phase,
        string? refineInstruction,
        IReadOnlyList<Character>? characters = null)
    {
        if (beat.SchemaVersion != SceneImageBeatAnalysisService.CurrentSchemaVersion)
            throw new InvalidOperationException("The selected beat uses an unsupported schema. Generate beats again.");
        if (string.IsNullOrWhiteSpace(pov))
            throw new InvalidOperationException("A POV is required to build a deterministic scene image prompt.");

        var isOmniscient = string.Equals(pov, SceneImagePovFramer.Omniscient, StringComparison.OrdinalIgnoreCase);
        var visibleCharacters = SceneImageRenderBriefBuilder.ResolveVisibleCharacters(beat, pov);
        var visibleNameSet = visibleCharacters
            .Select(character => character.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var profilesByName = (characters ?? [])
            .Where(character => !string.IsNullOrWhiteSpace(character.Name))
            .ToDictionary(character => character.Name!.Trim(), StringComparer.OrdinalIgnoreCase);
        var personaName = string.IsNullOrWhiteSpace(session.PersonaName) ? "You" : session.PersonaName.Trim();

        var excludedNames = beat.Characters
            .Select(character => character.Name)
            .Where(name => !visibleNameSet.Contains(name))
            .ToList();

        // ── Dense, Pony-tag-friendly prompt ────────────────────────────────────────────────
        // Pony/ComfyUI CLIP reads dense comma-separated tags, not caption prose. Lead with quality
        // + content rating token, then fold identity, wardrobe, pose/action, location, lighting,
        // mood, and POV framing into one dense line.
        var tags = new List<string>();

        var isExplicit = phase == NarrativePhase.Climax;

        // Head: FULL Pony quality string (short form is documented as much weaker and yields
        // deformed output) + a neutral content-rating tag for this retired reference path.
        tags.Add(PonyQualityTags);
        tags.Add("rating_explicit");

        // Count tags prevent Pony collapsing multiple people into a single figure.
        var countTag = BuildCountTag(visibleCharacters, profilesByName);
        if (!string.IsNullOrWhiteSpace(countTag))
            tags.Add(countTag);

        // Style + size/aspect + omniscient angle are INJECTED placeholders, not baked values.
        // They are substituted at render time with the current studio setting so changing options
        // does not require regenerating the prompt.
        tags.Add("{{style}}");
        tags.Add("{{size}}");

        // Primary scene: frozen beat + location + environment. Narrative prose is converted to
        // dense comma-separated tags (Pony reads tags, not sentence prose — validated 2026-08-23).
        // Only Omniscient narrates the complete event (incl. any remote observer). A participant POV
        // must NOT receive the full scene description — that leaks in characters/observers outside
        // the frame and muddles the act. Participant details come from labeled spatial facts below.
        if (isOmniscient)
        {
            AddTag(tags, ConvertProseToTags(beat.VisualDescription), excludedNames, cameraHolderName: null);
        }
        AddTag(tags, ConvertProseToTags(beat.Location), [], null);
        AddTag(tags, ConvertProseToTags(beat.Environment), [], null);
        AddTag(tags, ConvertProseToTags(beat.TimeOfDay), [], null);
        AddTag(tags, ConvertProseToTags(beat.Lighting), [], null);
        AddTag(tags, ConvertProseToTags(beat.Mood), [], null);

        // Visible cast: identity + wardrobe (forced nudity for explicit beats).
        foreach (var beatCharacter in visibleCharacters)
        {
            var identity = ResolveCanonicalIdentity(session, personaName, beatCharacter.Name, profilesByName);
            if (!string.Equals(identity, "identity not established", StringComparison.OrdinalIgnoreCase))
                tags.Add($"{beatCharacter.Name}: {identity}");

            var clothing = ResolveDeterministicClothing(session, personaName, beatCharacter.Name, beatCharacter.Clothing, profilesByName, isExplicit);
            if (!string.IsNullOrWhiteSpace(clothing))
                tags.Add($"{beatCharacter.Name}: {(EqualsNudity(clothing) ? "naked" : clothing)}");
        }

        // Spatial facts: labeled pose / action / position per visible character (projected for POV).
        foreach (var beatCharacter in visibleCharacters)
        {
            var spatialFacts = new List<string>();
            AddProjectedFact(spatialFacts, beatCharacter.Position, excludedNames, isOmniscient ? null : pov);
            AddProjectedFact(spatialFacts, beatCharacter.ActionOrObservation, excludedNames, isOmniscient ? null : pov);
            if (spatialFacts.Count == 0) continue;
            tags.Add($"{beatCharacter.Name}: {string.Join(", ", spatialFacts)}");
        }

        // Explicit anatomical detail: describe the act concretely for explicit beats only. For
        // non-explicit beats nothing is emitted (the scene/action tags already convey the action).
        var actClause = isOmniscient
            ? DescribeAct(beat, null, isExplicit)
            : DescribeAct(beat, pov, isExplicit);
        if (!string.IsNullOrWhiteSpace(actClause))
            tags.Add(actClause);

        // POV framing line.
        // For Omniscient, the camera angle is an injected placeholder ({{angle}}) substituted at
        // render time with the current studio selection; an explicit front/eye-level view tag is
        // added first because Pony defaults to overhead/top-down angles without one (validated).
        // Participant POVs bake their framing.
        if (string.Equals(pov, SceneImagePovFramer.Omniscient, StringComparison.OrdinalIgnoreCase))
        {
            tags.Add("External third-person camera (fly-on-the-wall), front view, eye level. {{angle}}");
        }
        else
        {
            tags.Add(SceneImagePovFramer.BuildFramingLine(beat, pov));
        }

        if (!string.IsNullOrWhiteSpace(refineInstruction))
            tags.Add(refineInstruction.Trim());

        var prompt = string.Join(", ", tags.Where(t => !string.IsNullOrWhiteSpace(t)));
        return prompt.Trim();
    }

    private static void AddTag(List<string> tags, string? value, IReadOnlyList<string> excludedNames, string? cameraHolderName)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var projected = ProjectFact(value, excludedNames, cameraHolderName);
        if (!string.IsNullOrWhiteSpace(projected))
            tags.Add(projected.Trim());
    }

    private static bool EqualsNudity(string clothing)
        => clothing.Contains("naked", StringComparison.OrdinalIgnoreCase)
           || clothing.Contains("nude", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Converts narrative prose into dense, comma-separated Pony-friendly tags. Pony reads tags and
    /// short phrases, not sentence prose — sentence punctuation is turned into commas and the result
    /// is capped to keep the prompt short.
    /// </summary>
    private static string ConvertProseToTags(string? prose)
    {
        if (string.IsNullOrWhiteSpace(prose)) return string.Empty;
        var phrases = prose
            .Split(['.', ';', '!', '?', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(part => part.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .Select(part => part.Trim().TrimEnd('.').Trim())
            .Where(part => part.Length > 0)
            .Take(24)
            .ToList();
        return string.Join(", ", phrases);
    }

    /// <summary>
    /// Builds Pony count tags for the visible cast (prevents person-collapse). Uses gender from
    /// character profiles when known; otherwise a neutral count.
    /// </summary>
    private static string? BuildCountTag(
        IReadOnlyList<SceneImageBeatCharacter> visibleCharacters,
        IReadOnlyDictionary<string, Character> profilesByName)
    {
        var names = visibleCharacters
            .Select(character => character.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();
        if (names.Count == 0) return null;

        var males = 0;
        var females = 0;
        var unknown = 0;
        foreach (var name in names)
        {
            if (profilesByName.TryGetValue(name, out var character))
            {
                var gender = character.Gender?.Trim();
                if (!string.IsNullOrWhiteSpace(gender) && gender.StartsWith("f", StringComparison.OrdinalIgnoreCase)) females++;
                else if (!string.IsNullOrWhiteSpace(gender) && gender.StartsWith("m", StringComparison.OrdinalIgnoreCase)) males++;
                else unknown++;
            }
            else unknown++;
        }

        if (unknown == 0)
        {
            var parts = new List<string>();
            if (males > 0) parts.Add(males == 1 ? "1man" : $"{males}men");
            if (females > 0) parts.Add(females == 1 ? "1woman" : $"{females}women");
            return string.Join(", ", parts);
        }
        return names.Count == 1 ? "1person" : $"{names.Count}people";
    }

    private static string ResolveDeterministicClothing(
        RolePlaySession session,
        string personaName,
        string name,
        string beatClothing,
        IReadOnlyDictionary<string, Character> profilesByName,
        bool isExplicit)
    {
        // Beat-stated clothing is authoritative whenever the beat actually states it — never
        // override a described outfit (e.g. "yellow sundress") with forced nudity for an explicit
        // policy; that contradiction was the validated failure mode (Pony rendered a mangled hybrid).
        if (!string.IsNullOrWhiteSpace(beatClothing)
            && !string.Equals(beatClothing, "not established", StringComparison.OrdinalIgnoreCase))
        {
            return beatClothing.Trim();
        }

        // The beat did not state clothing. For explicit/adult beats on a comfy-style backend,
        // nudity is the expected state so wardrobe never wrongly reintroduces casual clothing from a
        // profile during an explicit scene.
        if (isExplicit)
            return "naked";

        return ResolveProfileClothing(session, personaName, name, profilesByName);
    }

    /// <summary>
    /// Produces an explicit, anatomy-literal clause for the act. The beat's natural language usually
    /// euphemizes ("head of his cock remains inside her"); Pony/ComfyUI needs concrete anatomical
    /// action. For a participant POV, the act is framed from that character's own eyes (their body is
    /// visible). Omniscient gets a full external statement.
    /// </summary>
    private static string DescribeAct(SceneImageBeat beat, string? pov, bool isExplicit)
    {
        if (!isExplicit)
            return string.Empty;

        var povClause = string.IsNullOrWhiteSpace(pov)
            ? "external view of the couple"
            : $"{pov}'s first-person view, {pov}'s own body in frame";

        var marker = BuildExplicitPenetrationClause(beat);
        if (!string.IsNullOrWhiteSpace(marker))
            return $"{marker}, {povClause}";

        // Explicit but no penetration clause could be derived — emit only the framing rather than
        // pasting the beat's full prose description (which duplicates the scene tags and degrades
        // Pony output).
        return povClause;
    }

    /// <summary>
    /// Builds a short, concrete penetration/anatomy phrase from the beat layout. Returns empty when
    /// the beat does not clearly imply sex, so the act clause is simply omitted.
    /// </summary>
    private static string BuildExplicitPenetrationClause(SceneImageBeat beat)
    {
        // Identify the male participant (kneeling/mounted) vs the female participant (on her back
        // or all fours). The beat usually has both nude with matching locations.
        SceneImageBeatCharacter? man = null;
        SceneImageBeatCharacter? woman = null;
        foreach (var character in beat.Characters)
        {
            if (IsManBehind(character))
                man = man is null ? character : man;
            else if (IsWomanReceiving(character))
                woman = woman is null ? character : woman;
        }
        if (man is not null && woman is not null)
        {
            return $"{man.Name}'s erect cock penetrating {woman.Name}, penis visible entering her vagina, spread ass and anus visible, realistic genital anatomy";
        }
        if (man is not null)
        {
            return $"{man.Name}'s erect cock penetrating her, penis visible entering vagina, realistic genital anatomy";
        }

        var desc = beat.VisualDescription.ToLowerInvariant();
        if (desc.Contains("cock", StringComparison.Ordinal) || desc.Contains("penetrat", StringComparison.Ordinal)
            || desc.Contains("enter", StringComparison.Ordinal) || desc.Contains("inside her", StringComparison.Ordinal))
        {
            return "erect penis penetrating her vagina, penis visible inside her, realistic genital anatomy";
        }
        return string.Empty;
    }

    private static bool IsWomanReceiving(SceneImageBeatCharacter c)
    {
        if (string.IsNullOrWhiteSpace(c.Name)) return false;
        var text = $"{c.Clothing} {c.Position} {c.ActionOrObservation}".ToLowerInvariant();
        // Receiving poses: on her back / all fours / arching / spread.
        return IsNaked(text)
            && (text.Contains("all fours", StringComparison.Ordinal)
                || text.Contains("on her back", StringComparison.Ordinal)
                || text.Contains("back arched", StringComparison.Ordinal)
                || text.Contains("on the bed", StringComparison.Ordinal)
                || text.Contains("spread", StringComparison.Ordinal));
    }

    private static bool IsManBehind(SceneImageBeatCharacter c)
    {
        if (string.IsNullOrWhiteSpace(c.Name)) return false;
        var text = $"{c.Clothing} {c.Position} {c.ActionOrObservation}".ToLowerInvariant();
        // Mounting/driving poses: kneeling/mounted/behind, gripping, thrusting, penetrating, entering.
        return text.Contains("naked", StringComparison.Ordinal)
            && (text.Contains("behind", StringComparison.Ordinal)
                || text.Contains("kneel", StringComparison.Ordinal)
                || text.Contains("on top", StringComparison.Ordinal)
                || text.Contains("gripp", StringComparison.Ordinal)
                || text.Contains("thrust", StringComparison.Ordinal)
                || text.Contains("penetrat", StringComparison.Ordinal)
                || text.Contains("enter", StringComparison.Ordinal)
                || text.Contains("pushing into", StringComparison.Ordinal));
    }

    private static bool IsNaked(string value)
        => value.Contains("naked", StringComparison.OrdinalIgnoreCase)
           || value.Contains("nude", StringComparison.OrdinalIgnoreCase);

    private static void AddProjectedFact(
        List<string> facts,
        string? value,
        IReadOnlyList<string> excludedNames,
        string? cameraHolderName)
    {
        var projected = ProjectFact(value, excludedNames, cameraHolderName);
        if (!string.IsNullOrWhiteSpace(projected))
            facts.Add(projected);
    }

    private static string? ProjectFact(
        string? value,
        IReadOnlyList<string> excludedNames,
        string? cameraHolderName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var projected = string.IsNullOrWhiteSpace(cameraHolderName)
            ? value.Trim()
            : value.Trim().Replace(cameraHolderName, "the unseen viewpoint", StringComparison.OrdinalIgnoreCase);
        var remainingExcludedNames = excludedNames
            .Where(name => !string.Equals(name, cameraHolderName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return ReferencesExcludedCharacter(projected, remainingExcludedNames) ? null : projected;
    }

    private static bool ReferencesExcludedCharacter(string? value, IReadOnlyList<string> excludedNames)
        => !string.IsNullOrWhiteSpace(value)
            && excludedNames.Any(name => value.Contains(name, StringComparison.OrdinalIgnoreCase));

    private static string ResolveCanonicalIdentity(
        RolePlaySession session,
        string personaName,
        string name,
        IReadOnlyDictionary<string, Character> profilesByName)
    {
        if (profilesByName.TryGetValue(name, out var character))
        {
            var identity = PhysicalAttributesFormatter.FormatVisualBlock(character.PhysicalAttributes);
            if (!string.IsNullOrWhiteSpace(identity)) return identity;
            if (!string.IsNullOrWhiteSpace(character.Description))
                return "Description — " + Truncate(character.Description, CharacterAppearanceDescriptionMaxChars);
        }
        else if (string.Equals(name, personaName, StringComparison.OrdinalIgnoreCase))
        {
            var identity = PhysicalAttributesFormatter.FormatVisualBlock(session.PersonaPhysicalAttributes);
            if (!string.IsNullOrWhiteSpace(identity)) return identity;
            if (!string.IsNullOrWhiteSpace(session.PersonaDescription))
                return "Description — " + Truncate(session.PersonaDescription, CharacterAppearanceDescriptionMaxChars);
        }

        return "identity not established";
    }

    private static string ResolveProfileClothing(
        RolePlaySession session,
        string personaName,
        string name,
        IReadOnlyDictionary<string, Character> profilesByName)
    {
        if (profilesByName.TryGetValue(name, out var character))
            return PhysicalAttributesFormatter.FormatVisualClothing(character.PhysicalAttributes);
        return string.Equals(name, personaName, StringComparison.OrdinalIgnoreCase)
            ? PhysicalAttributesFormatter.FormatVisualClothing(session.PersonaPhysicalAttributes)
            : string.Empty;
    }

    /// <summary>
    /// Pony tag-dialect system prompt.
    ///
    /// <para>
    /// B-135: the text lives in <see cref="SceneImageCompilerSystemPrompts"/> so the per-checkpoint profile rows are
    /// seeded from the same source this builder compiles with. Same text, moved.
    /// </para>
    /// </summary>
    private static string BuildSystemPrompt() => SceneImageCompilerSystemPrompts.PonyTagsBeat;

    /// <summary>
    /// Pony tag-dialect system prompt for the canonical-brief path.
    ///
    /// <para>
    /// B-135: the text lives in <see cref="SceneImageCompilerSystemPrompts"/>. Same text, moved.
    /// </para>
    /// </summary>
    private static string BuildCanonicalSystemPrompt() => SceneImageCompilerSystemPrompts.PonyTagsCanonical;

    private static string BuildCanonicalUserPrompt(
        CompiledMediaBrief brief,
        string pov,
        SceneImageStudioSettings settings,
        ImageContentPolicy policy,
        string? refineInstruction,
        IReadOnlyList<Character>? characters,
        IReadOnlyDictionary<string, string>? appearanceOverrides,
        IReadOnlyDictionary<string, string>? canonicalAppearance = null,
        ScenePromptOverrides? effectiveOverrides = null,
        IReadOnlyList<ReferenceApplicationSelection>? referenceBindings = null,
        SceneImagePovProjection.Projection? povProjection = null,
        IReadOnlyDictionary<string, string>? appearanceElementOverrides = null)
    {
        var sb = new StringBuilder();
        // The brief is the SINGLE semantic source. The provider-request snapshot restates it and used to hand back
        // every element an override had removed, which is why it is not sent (debug 052); the DB record keeps it for
        // provenance. Only the brief reaches the pre-processor. Mirrors the SDXL canonical path.
        //
        // B-161: the operator's frame override is applied BEFORE the brief is handed over, so the frame the model reads
        // is the frame the render will use — otherwise the prose states the compiled framing while the appended block
        // states the operator's, and one prompt carries two cameras. A brief with no frame has none to correct.
        var blocking = SceneBlockingJson.TryRead(brief.SemanticInputSnapshotJson);
        // B-166 D7: the Omniscient lean comes from the value snapshotted into the brief; a participant POV is
        // egocentric and takes none, and an explicit operator framing always wins.
        var omniscientLean = string.Equals(pov.Trim(), SceneImagePovFramer.Omniscient, StringComparison.OrdinalIgnoreCase)
            ? blocking?.Camera.OmniscientShotSize
            : null;
        var effectiveBlocking = blocking is null
            ? null
            : SceneBlockingResolver.ApplyForPrompt(blocking, settings.SceneBlockingOverride, omniscientLean);
        // POV is a FRAMING dimension (CR-006 P5). Same projection as the natural-language families, so the tag dialect
        // and the prose dialect describe the same frame instead of two wide shots with a different name on them. The
        // caller resolves it from the COMPILED brief; a direct caller gets it resolved here.
        var projection = povProjection ?? SceneImagePovProjection.Resolve(
            brief, pov, effectiveBlocking,
            cameraHolderPartsMode: settings.CameraHolderParts, cameraHolderPartsText: settings.CameraHolderPartsText);
        sb.AppendLine("CANONICAL STILL BRIEF (the selected facts this request must realize):");
        // A reference-supplied room also drops the frame rationale: it is prose ABOUT the room and the compiler echoes
        // it as room description. The frame itself — camera and placements — is untouched.
        var promptBlocking = effectiveBlocking is not null && projection.SceneSuppliedByReference
            ? effectiveBlocking with { Rationale = string.Empty }
            : effectiveBlocking;
        var briefJson = projection.IsOmniscient
            ? SceneBlockingJson.Replace(brief.SemanticInputSnapshotJson, promptBlocking)
            : SceneBlockingJson.WithoutBlocking(brief.SemanticInputSnapshotJson);
        if (projection.SceneSuppliedByReference)
        {
            briefJson = SceneImagePovProjection.DropCharacterLocations(briefJson);
        }
        // B-166 POV fix: the camera holder is not a subject, so the compiler must not be handed their description.
        if (!projection.IsOmniscient)
        {
            briefJson = SceneImagePovProjection.DropViewpoint(briefJson, projection.UnseenViewpointProfileKey);
        }
        // B-167 Part B: labelled facts instead of the raw snapshot; an operator-edited value is marked as intent.
        sb.AppendLine(StillBriefFactSheet.Render(
            briefJson,
            effectiveOverrides,
            projection.UnseenViewpointProfileKey,
            ParticipantNames.FromProjection(projection)));
        var appearanceBlock = CanonicalCharacterAppearance.BuildBlock(brief, pov, characters, appearanceOverrides, canonicalAppearance, appearanceElementOverrides);
        if (!string.IsNullOrWhiteSpace(appearanceBlock))
        {
            sb.AppendLine(appearanceBlock);
            sb.AppendLine();
        }
        // The camera holder is the CAMERA, not a subject: putting "PRODUCTION POV: Becky" in front of the compiler is
        // what produced "as seen by Becky" (record f5a2a9df). The natural-language families already state this without
        // the name; the tag families must do the same or the same name reaches the caption.
        sb.AppendLine(projection is { IsOmniscient: false }
            ? "PRODUCTION POV: a participant standing in the scene — that person IS the camera and is never in the picture."
            : $"PRODUCTION POV: {pov}");
        sb.AppendLine(projection.ToPromptText(
            CanonicalCharacterAppearance.GenderByProfileKey(projection, characters)));
        sb.AppendLine($"IMAGE SETTINGS: style={settings.Style}; size={settings.ImageSize}; aspect={settings.AspectRatio}; policy={policy}");
        sb.AppendLine($"EXPLICITNESS: {SceneImageExplicitnessWording.Directive(settings.Explicitness)}");
        if (!string.IsNullOrWhiteSpace(refineInstruction))
            sb.AppendLine($"REFINE INSTRUCTION: {refineInstruction.Trim()}");

        // Both halves of prompt adaptation reach the pre-processor here too: the removal notice (so it does not
        // re-derive an element an override took out) and the reference-role clause (so each reference IMAGE is
        // named rather than averaged with its neighbours).
        var removalNotice = ScenePromptRemovalNotice.Build(effectiveOverrides ?? settings.PromptOverrides, characters);
        if (!string.IsNullOrWhiteSpace(removalNotice))
        {
            sb.AppendLine();
            sb.AppendLine(removalNotice);
        }

        // B-157 T5: the same blocking the snapshot carries, so the prose and the appended role block agree.
        // B-161: the operator's frame override is applied first, so the positions AND the camera the prose names are
        // the ones the render will use. A participant POV has no external frame — the projection above owns its camera,
        // so positional reference naming is withheld rather than asserting a placement it contradicts.
        var roleClause = ReferenceRoleClauses.ForPreprocessor(
            referenceBindings, projection.IsOmniscient ? effectiveBlocking : null);
        if (!string.IsNullOrWhiteSpace(roleClause))
        {
            sb.AppendLine();
            sb.AppendLine(roleClause);
        }

        return sb.ToString();
    }

    private static void ValidateCanonicalBrief(CompiledMediaBrief brief, string pov)
    {
        CompiledMediaContractValidator.ValidateBrief(brief);
        if (brief.MediaKind != MediaProductionKind.StillImage || brief.Status != MediaCompilerStatus.Complete)
            throw new InvalidOperationException("Canonical scene-image prompt generation requires a complete compiled Still brief.");
        if (string.IsNullOrWhiteSpace(pov))
            throw new InvalidOperationException("Canonical scene-image prompt generation requires the production group POV.");
    }

    private static string BuildUserPrompt(
        RolePlaySession session,
        RolePlayInteraction interaction,
        AdaptiveScenarioState scenarioState,
        SceneImageStudioSettings settings,
        ImageContentPolicy resolvedPolicy,
        NarrativePhase phase,
        string? excerptOverride,
        string? refineInstruction,
        IReadOnlyList<Character>? characters,
        SceneImageBeat? selectedBeat,
        string? pov)
    {
        var sb = new StringBuilder();

        var moment = string.IsNullOrWhiteSpace(excerptOverride) ? interaction.Content : excerptOverride;
        if (moment.Length > InputExcerptMaxChars)
        {
            moment = moment[..InputExcerptMaxChars];
        }

        sb.AppendLine("STORY MOMENT:");

        // Edge case: interaction content is empty/too short to depict. Fall back to the scene
        // context so the pre-processor still has depictable material rather than a blank prompt.
        if (string.IsNullOrWhiteSpace(moment) || moment.Trim().Length < 2)
        {
            sb.AppendLine("(The story moment text is empty. Depict the current scene using the context below.)");
            var setting = scenarioState.CurrentSceneLocation ?? "the current scene";
            var timeOfDay = scenarioState.CurrentTimeOfDay.ToString();
            sb.AppendLine($"- Setting: {setting}, {timeOfDay}");
            if (!string.IsNullOrWhiteSpace(interaction.ActorName))
            {
                sb.AppendLine($"- Character: {interaction.ActorName}");
            }
        }
        else
        {
            sb.AppendLine(moment);
        }
        sb.AppendLine();

        sb.AppendLine("SCENE CONTEXT:");
        sb.AppendLine($"- Actor: {interaction.ActorName}");
        sb.AppendLine($"- Setting: {scenarioState.CurrentSceneLocation ?? "unknown"}");
        sb.AppendLine($"- Time of day: {scenarioState.CurrentTimeOfDay}");
        sb.AppendLine($"- Narrative phase: {phase}");
        sb.AppendLine($"- Resolved intensity: {session.LastResolvedIntensityLabel ?? "unknown"}");
        sb.AppendLine("- Choose the Pony rating tag from what the scene depicts: rating_explicit for explicit sexual acts or visible genitals, rating_questionable for suggestive content or partial nudity, rating_safe for non-sexual content. Base it on the depicted content, not on narrative phase.");

        // Characters present: resolved via the authoritative presence model (CR-006 P1) so the
        // line shows real character names, not role labels.
        var participants = SceneImageParticipantResolver.ResolveParticipants(session, interaction, scenarioState, characters);
        var presentNames = participants
            .Where(p => p.Presence != SceneImageParticipantResolver.Presence.Observer)
            .Select(p => p.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(4)
            .ToList();
        if (presentNames.Count > 0)
        {
            sb.AppendLine($"- Characters present: {string.Join(", ", presentNames)}");
        }
        if (!string.IsNullOrWhiteSpace(session.PersonaDescription))
        {
            sb.AppendLine($"- Persona: {Truncate(session.PersonaDescription, 200)}");
        }

        if (interaction.WasInSexScene == true)
        {
            sb.AppendLine("- In-encounter: yes (explicit story beat)");
        }
        sb.AppendLine();

        var appearanceBlock = selectedBeat is null
            ? BuildCharacterAppearanceBlock(session, interaction, scenarioState, characters)
            : BuildBeatCharacterAppearanceBlock(session, selectedBeat, pov, characters);
        if (!string.IsNullOrWhiteSpace(appearanceBlock))
        {
            sb.AppendLine(appearanceBlock);
            sb.AppendLine();
        }

        if (selectedBeat is null)
        {
            var clothingBlock = BuildCharacterClothingBlock(session, interaction, scenarioState, characters);
            if (!string.IsNullOrWhiteSpace(clothingBlock))
            {
                sb.AppendLine(clothingBlock);
                sb.AppendLine();
            }
        }

        sb.AppendLine("IMAGE SETTINGS:");
        sb.AppendLine($"- Style: {settings.Style}");
        sb.AppendLine($"- Size/Aspect: {settings.ImageSize}{(string.IsNullOrWhiteSpace(settings.AspectRatio) ? "" : $" / {settings.AspectRatio}")}");

        var explicitAllowed = phase == NarrativePhase.Climax;
        sb.AppendLine($"- Explicitness: {(explicitAllowed ? "explicit content allowed" : "non-explicit / implied only")}");
        sb.AppendLine();

        if (!string.IsNullOrWhiteSpace(refineInstruction))
        {
            sb.AppendLine($"REFINE INSTRUCTION (apply to the existing prompt direction): {refineInstruction.Trim()}");
            sb.AppendLine("Adjust the prompt accordingly; keep the same subject matter unless instructed otherwise.");
        }

        return sb.ToString();
    }

    internal static string BuildBeatCharacterAppearanceBlock(
        RolePlaySession session,
        SceneImageBeat beat,
        string? pov,
        IReadOnlyList<Character>? characters)
    {
        var depictedNames = SceneImageRenderBriefBuilder
            .ResolveVisibleCharacters(beat, pov ?? throw new InvalidOperationException("A POV is required to build beat character appearance."))
            .Select(character => character.Name);
        var orderedNames = depictedNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (orderedNames.Count == 0)
            return string.Empty;

        var charactersByName = (characters ?? [])
            .Where(character => !string.IsNullOrWhiteSpace(character.Name))
            .ToDictionary(character => character.Name!.Trim(), StringComparer.OrdinalIgnoreCase);
        var personaName = string.IsNullOrWhiteSpace(session.PersonaName) ? "You" : session.PersonaName.Trim();
        var entries = new List<(string Name, string Appearance)>();
        foreach (var name in orderedNames)
        {
            string? appearance = null;
            if (charactersByName.TryGetValue(name, out var character))
            {
                appearance = PhysicalAttributesFormatter.FormatVisualBlock(character.PhysicalAttributes);
                if (string.IsNullOrWhiteSpace(appearance) && !string.IsNullOrWhiteSpace(character.Description))
                    appearance = "Description — " + Truncate(character.Description, CharacterAppearanceDescriptionMaxChars);
            }
            else if (string.Equals(name, personaName, StringComparison.OrdinalIgnoreCase))
            {
                appearance = PhysicalAttributesFormatter.FormatVisualBlock(session.PersonaPhysicalAttributes);
                if (string.IsNullOrWhiteSpace(appearance) && !string.IsNullOrWhiteSpace(session.PersonaDescription))
                    appearance = "Description — " + Truncate(session.PersonaDescription, CharacterAppearanceDescriptionMaxChars);
            }

            entries.Add((name, string.IsNullOrWhiteSpace(appearance) ? "not established" : appearance));
        }

        var block = new StringBuilder();
        block.AppendLine("DEPICTED CHARACTER APPEARANCE (AUTHORITATIVE FIXED IDENTITY — include every line below in the image prompt):");
        foreach (var (name, appearance) in entries)
            block.AppendLine($"- {name}: {appearance}");
        return block.ToString();
    }

    /// <summary>
    /// Builds the CHARACTER APPEARANCE (FIXED IDENTITY) block: one line per relevant character with
    /// their stable visual descriptors (hair, eyes, skin, body type, age, marks). The pre-processor
    /// is instructed to reproduce these verbatim so every image of a character shows the SAME person.
    ///
    /// Included characters are resolved by <see cref="SceneImageParticipantResolver"/> (CR-006 P1):
    /// the interaction's actor (always), characters present at the scene location, characters
    /// actively in the encounter, and characters named in the story moment text. The persona is only
    /// included when it actually participates — it is no longer always injected.
    ///
    /// Appearance source: structured <see cref="PhysicalAttributes"/> via
    /// <see cref="PhysicalAttributesFormatter.FormatVisualBlock"/> (visual-only — no measurements or
    /// intimate fields). Falls back to the character's free-text Description only when no structured
    /// attributes exist. Characters with no appearance data are omitted entirely.
    /// </summary>
    internal static string BuildCharacterAppearanceBlock(
        RolePlaySession session,
        RolePlayInteraction interaction,
        AdaptiveScenarioState scenarioState,
        IReadOnlyList<Character>? characters)
    {
        var charactersById = (characters ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Id))
            .ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
        var charactersByName = (characters ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .ToDictionary(c => c.Name!.Trim(), StringComparer.OrdinalIgnoreCase);

        var entries = new List<(string Name, string Appearance)>();

        // Resolve participants via the authoritative presence model (CR-006 P1).
        var participants = SceneImageParticipantResolver.ResolveParticipants(session, interaction, scenarioState, characters);

        foreach (var participant in participants)
        {
            if (entries.Count >= 5) break;

            // Resolve the appearance for this participant (scenario character or persona).
            string? appearance = null;
            if (charactersByName.TryGetValue(participant.Name, out var character))
            {
                appearance = PhysicalAttributesFormatter.FormatVisualBlock(character.PhysicalAttributes);
                if (string.IsNullOrWhiteSpace(appearance) && !string.IsNullOrWhiteSpace(character.Description))
                {
                    appearance = "Description — " + Truncate(character.Description, CharacterAppearanceDescriptionMaxChars);
                }
            }
            else if (string.Equals(participant.Name, personaName(session), StringComparison.OrdinalIgnoreCase))
            {
                var personaCharacter = ResolvePersonaCharacter(session, charactersById, charactersByName);
                appearance = personaCharacter?.PhysicalAttributes is not null
                    ? PhysicalAttributesFormatter.FormatVisualBlock(personaCharacter.PhysicalAttributes)
                    : PhysicalAttributesFormatter.FormatVisualBlock(session.PersonaPhysicalAttributes);
                if (string.IsNullOrWhiteSpace(appearance) && !string.IsNullOrWhiteSpace(session.PersonaDescription))
                {
                    appearance = "Description — " + Truncate(session.PersonaDescription, CharacterAppearanceDescriptionMaxChars);
                }
            }

            if (!string.IsNullOrWhiteSpace(appearance))
            {
                entries.Add((participant.Name, appearance));
            }
        }

        if (entries.Count == 0) return string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine("CHARACTER APPEARANCE (FIXED IDENTITY — reproduce these exact visual descriptors in the image prompt so the same character looks the same in every image):");
        foreach (var (name, appearance) in entries)
        {
            sb.AppendLine($"- {name}: {appearance}");
        }
        return sb.ToString();
    }

    private static string personaName(RolePlaySession session)
        => string.IsNullOrWhiteSpace(session.PersonaName) ? "You" : session.PersonaName.Trim();

    /// <summary>
    /// Builds the CHARACTER CLOTHING block: one line per participant with their consistent clothing.
    /// Clothing source priority (CR-006 clothing consistency):
    ///   1. Turn data — clothing described in the story moment text (e.g. "she was wearing a red dress")
    ///   2. Character profile — <c>PhysicalAttributes.ClothingStyle</c>
    ///   3. Default clothing — <c>PhysicalAttributes.DefaultClothing</c>
    /// This ensures the same character wears the same clothes across images unless the turn
    /// explicitly describes otherwise.
    /// </summary>
    internal static string BuildCharacterClothingBlock(
        RolePlaySession session,
        RolePlayInteraction interaction,
        AdaptiveScenarioState scenarioState,
        IReadOnlyList<Character>? characters)
    {
        var charactersById = (characters ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Id))
            .ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
        var charactersByName = (characters ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .ToDictionary(c => c.Name!.Trim(), StringComparer.OrdinalIgnoreCase);

        var entries = new List<(string Name, string Clothing)>();

        // Resolve participants via the authoritative presence model (CR-006 P1).
        var participants = SceneImageParticipantResolver.ResolveParticipants(session, interaction, scenarioState, characters);

        foreach (var participant in participants)
        {
            if (entries.Count >= 5) break;

            // 1. Turn data — clothing mentioned in the story moment text.
            var turnClothing = ExtractClothingFromText(interaction.Content, participant.Name);
            if (!string.IsNullOrWhiteSpace(turnClothing))
            {
                entries.Add((participant.Name, turnClothing));
                continue;
            }

            // 2/3. Character profile ClothingStyle → DefaultClothing.
            string? clothing = null;
            if (charactersByName.TryGetValue(participant.Name, out var character))
            {
                clothing = PhysicalAttributesFormatter.FormatVisualClothing(character.PhysicalAttributes);
            }
            else if (string.Equals(participant.Name, personaName(session), StringComparison.OrdinalIgnoreCase))
            {
                var personaCharacter = ResolvePersonaCharacter(session, charactersById, charactersByName);
                clothing = personaCharacter?.PhysicalAttributes is not null
                    ? PhysicalAttributesFormatter.FormatVisualClothing(personaCharacter.PhysicalAttributes)
                    : PhysicalAttributesFormatter.FormatVisualClothing(session.PersonaPhysicalAttributes);
            }

            if (!string.IsNullOrWhiteSpace(clothing))
            {
                entries.Add((participant.Name, clothing));
            }
        }

        if (entries.Count == 0) return string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine("CHARACTER CLOTHING (consistent outfit — reproduce these exact clothing descriptors in the image prompt so the same character wears the same clothes in every image):");
        foreach (var (name, clothing) in entries)
        {
            sb.AppendLine($"- {name}: {clothing}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// Attempts to extract clothing for a character from the story moment text. Looks for a
    /// clothing phrase near the character's name (e.g. "Becky was wearing a red dress"). Returns
    /// null when no clothing is described for that character.
    /// </summary>
    private static string? ExtractClothingFromText(string? content, string characterName)
    {
        if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(characterName))
        {
            return null;
        }

        var lower = content.ToLowerInvariant();
        var nameLower = characterName.ToLowerInvariant();

        // Look for clothing phrases: "wearing", "dressed in", "in a", "clad in", "outfit".
        var clothingMarkers = new[] { "wearing", "dressed in", "clad in", "outfit", "in a" };
        foreach (var marker in clothingMarkers)
        {
            var markerIndex = lower.IndexOf(marker);
            if (markerIndex < 0) continue;

            // The character must be mentioned near the clothing phrase (within ~60 chars before).
            var windowStart = Math.Max(0, markerIndex - 60);
            var window = lower.Substring(windowStart, markerIndex - windowStart);
            if (!window.Contains(nameLower)) continue;

            // Extract up to ~80 chars after the marker as the clothing description.
            var start = markerIndex + marker.Length;
            var end = Math.Min(content.Length, start + 80);
            var clothing = content.Substring(start, end - start).Trim();
            // Cut at a sentence/punctuation boundary.
            var cut = clothing.IndexOfAny(new[] { '.', ';', ',', '!' });
            if (cut > 0)
            {
                clothing = clothing[..cut];
            }
            clothing = clothing.Trim();
            if (clothing.Length > 2)
            {
                return clothing;
            }
        }

        return null;
    }

    private static Character? ResolvePersonaCharacter(
        RolePlaySession session,
        IReadOnlyDictionary<string, Character> charactersById,
        IReadOnlyDictionary<string, Character> charactersByName)
    {
        // Prefer an explicit persona character id, then the IsPersona flag, then the persona name.
        if (!string.IsNullOrWhiteSpace(session.PersonaCharacterId)
            && charactersById.TryGetValue(session.PersonaCharacterId, out var byId))
        {
            return byId;
        }

        var byFlag = charactersById.Values.FirstOrDefault(c => c.IsPersona);
        if (byFlag is not null) return byFlag;

        if (!string.IsNullOrWhiteSpace(session.PersonaName)
            && charactersByName.TryGetValue(session.PersonaName.Trim(), out var byName))
        {
            return byName;
        }

        return null;
    }

    private static void AddAppearanceEntry(
        List<(string Name, string Appearance)> entries,
        string name,
        DreamGenClone.Domain.Templates.PhysicalAttributes? attributes,
        string? description)
    {
        var appearance = PhysicalAttributesFormatter.FormatVisualBlock(attributes);
        if (string.IsNullOrWhiteSpace(appearance) && !string.IsNullOrWhiteSpace(description))
        {
            appearance = "Description — " + Truncate(description, CharacterAppearanceDescriptionMaxChars);
        }
        if (string.IsNullOrWhiteSpace(appearance)) return;
        if (entries.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))) return;
        entries.Add((name, appearance));
    }

    private static string Truncate(string value, int maxChars)
    {
        return value.Length <= maxChars ? value : value[..maxChars];
    }

    /// <summary>
    /// Builds the FULL TURN CONTEXT block (CR-006 P2): the sibling interactions of the selected
    /// interaction's turn, so the pre-processor sees the complete scene. The Narrative (omniscient)
    /// interaction is highlighted as the richest setting source. The selected interaction itself is
    /// excluded (it is already the STORY MOMENT).
    /// </summary>
    private static string BuildFullTurnContextBlock(FullTurnContext fullTurn, RolePlayInteraction selected)
    {
        var siblings = fullTurn.Interactions
            .Where(x => !string.Equals(x.Id, selected.Id, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.CreatedAt)
            .Take(6)
            .ToList();

        if (siblings.Count == 0) return string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine("FULL TURN CONTEXT (the other interactions from this same turn — use for setting, environment, and who is present):");
        foreach (var interaction in siblings)
        {
            var actor = string.IsNullOrWhiteSpace(interaction.ActorName) ? "Unknown" : interaction.ActorName;
            var content = Truncate(interaction.Content, 400);
            sb.AppendLine($"- [{actor}]: {content}");
        }
        return sb.ToString();
    }
}
