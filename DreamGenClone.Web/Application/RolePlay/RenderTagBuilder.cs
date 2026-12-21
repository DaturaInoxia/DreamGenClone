using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// Everything known about a render at the moment its tags are built.
///
/// <para>
/// Split into two kinds of fact on purpose, because they have different owners. <see cref="DeclaredTags"/> are the
/// names only the CALLER knows — the character's display name, the suite cell that was rendered, the wardrobe and
/// location the operator picked, the sex position they typed. The rest are facts the RENDER knows for itself: the
/// pose preset it loaded, the scene LoRAs it resolved, the presets it applied, the model it used.
/// </para>
///
/// <para>
/// Nothing here is inferred from the prompt text or the pixels. A tag is a claim that a search will act on, so a
/// guessed one — "this looks like missionary" — is worse than a missing one.
/// </para>
/// </summary>
public sealed record RenderTagRequest
{
    /// <summary>The caller's own tags, already in catalog shape (<c>prefix:value</c>).</summary>
    public IReadOnlyList<string>? DeclaredTags { get; init; }

    /// <summary>The asset the image belongs to, from which an owner tag is derived by its TYPE.</summary>
    public string? AssetName { get; init; }

    public SceneAssetType? AssetType { get; init; }

    /// <summary>
    /// The model's registered DISPLAY NAME — the label the operator picked in Model Manager, e.g.
    /// "Qwen-Image-2.1 Noct Q Uncensored (Local ComfyUI)" — as the resolution produced it. It is the ONLY source of
    /// the model tag: the registered row's id is a GUID and the checkpoint identifier is a file name, and neither is
    /// the name an operator sees when choosing the model, so neither is carried here. A caller that resolved no
    /// display name contributes no model tag (see <c>ImageTagCatalog</c> on "not declared is not a tag").
    /// </summary>
    public string? ModelDisplayName { get; init; }

    /// <summary>The pose preset that conditioned the render, when a library preset was used.</summary>
    public PosePreset? Pose { get; init; }

    /// <summary>The library the preset came from, when the caller resolved it.</summary>
    public string? PoseLibraryName { get; init; }

    /// <summary>
    /// The stance the payload carried when NO library preset did (a saved skeleton pose). Parsed from the enum name
    /// the payload stores, so a render conditioned on a bare stance is still findable by "kneeling".
    /// </summary>
    public string? PoseStance { get; init; }

    /// <summary>The scene LoRAs that were chained into this render.</summary>
    public IReadOnlyList<ResolvedSceneLora>? SceneLoras { get; init; }

    /// <summary>The lighting / expression presets this render applied.</summary>
    public IReadOnlyList<AppliedImagePreset>? AppliedPresets { get; init; }
}

/// <summary>
/// Builds the tag list one rendered image is stored with, from the facts the render has.
///
/// <para>
/// Its whole job is to be the ONLY place that decides which facts become tags, so two render paths cannot tag the
/// same image differently. It composes nothing itself: every word comes from <see cref="ImageTagCatalog"/>, which
/// owns the vocabulary and the normalization, and every fact comes from the request.
/// </para>
///
/// <para>
/// <b>What it does NOT tag, and why.</b> A character LoRA is carried as an ARTIFACT ID (<c>SceneImageCharacterLoraSelection</c>),
/// and an id is not a word anybody searches for; resolving it to the artifact's name needs a repository this builder
/// deliberately does not take, so a host that knows the LoRA's name declares it instead. Reference bindings are ids
/// for the same reason: the review panel resolves them to names for display, which is where a name belongs.
/// </para>
/// </summary>
public static class RenderTagBuilder
{
    /// <summary>
    /// The tag list for one image: declared tags first (the caller's stated facts), then what the render derived, with
    /// duplicates removed in that order so the stored list is reproducible rather than incidental.
    /// </summary>
    public static IReadOnlyList<string> Build(RenderTagRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // 1. What the caller declared — the operator's own words AND, on a reload, the loaded image's own tags. Kept
        //    first so an operator's words are not reordered behind derived ones; the axis rule below decides which of
        //    them survive beside the render's own facts.
        var declared = request.DeclaredTags is { Count: > 0 } ? request.DeclaredTags.ToList() : [];

        // 2. What the render states for itself, from the facts it resolved.
        var derived = new List<string?>();

        // 2a. The owner of the image, by the asset's type. A CharacterFace/CharacterBody pack asset belongs to a
        //     character, so it is tagged as one - the two are the same person and searching for them separately would
        //     split a character's pictures in half. A FALLBACK: when the caller already declared the axis (the
        //     composer states the SUBJECT's character, a reload carries the image's own), the caller's value is the
        //     more specific fact and the container's name must not sit beside it as a second character.
        if (!string.IsNullOrWhiteSpace(request.AssetName) && request.AssetType is { } type)
        {
            var ownerAxis = type switch
            {
                SceneAssetType.Character or SceneAssetType.CharacterFace or SceneAssetType.CharacterBody
                    or SceneAssetType.CharacterPoses => ImageTagCatalog.Character,
                SceneAssetType.Location => ImageTagCatalog.Location,
                SceneAssetType.Wardrobe => ImageTagCatalog.Wardrobe,
                _ => null
            };
            if (ownerAxis is not null && declared.All(tag => AxisOf(tag) != ownerAxis))
            {
                derived.Add(ImageTagCatalog.Tag(ownerAxis, request.AssetName));
            }
        }

        // 2b. The pose. The preset carries the four metadata axes as ENUMS (the honest source); a payload stance
        //     string is only consulted when there is no preset, because it is the weaker record of the same fact.
        if (request.Pose is { } pose)
        {
            derived.AddRange(ImageTagCatalog.FromPosePreset(pose, request.PoseLibraryName));
        }
        else if (!string.IsNullOrWhiteSpace(request.PoseStance))
        {
            derived.Add(ImageTagCatalog.StanceFromName(request.PoseStance));
        }

        // 2c. The presets that shaped the render, by the WORD in their key ("image.preset.expression.laughing" ->
        //     "expression:laughing"), which is the word the operator picked in the picker.
        foreach (var preset in request.AppliedPresets ?? [])
        {
            var word = LastSegment(preset.Key);
            derived.Add(preset.Axis switch
            {
                ImagePresetAxis.Expression => ImageTagCatalog.Tag(ImageTagCatalog.Expression, word),
                ImagePresetAxis.Lighting => ImageTagCatalog.Tag(ImageTagCatalog.Lighting, word),
                _ => null
            });
        }

        // 2d. The scene LoRAs, by the catalog's own purpose ("Krea2 NSFW unlock", "Cowgirl act LoKr"). The purpose is
        //     what makes "which act LoRA was in this render" a query instead of a file-name grep; it falls back to the
        //     file's stem only when the catalog recorded no purpose, because the file name is at least a real word.
        foreach (var lora in request.SceneLoras ?? [])
        {
            derived.Add(ImageTagCatalog.Tag(
                ImageTagCatalog.SceneLora,
                string.IsNullOrWhiteSpace(lora.Purpose) ? Stem(lora.FileName) : lora.Purpose));
        }

        // 2e. The model tag is the model's registered DISPLAY NAME — the label the operator picks in Model Manager,
        //     and the word they would type to find the images it made. Neither the registered row id (a GUID) nor the
        //     checkpoint identifier (a file name) is substituted for it: a GUID in a tag list looks like provenance
        //     while finding nothing (found live on the asset review page, 2026-11-15), and a file name is not what the
        //     model is CALLED anywhere in the app. A caller that resolved no display name contributes NO tag, never a
        //     placeholder.
        derived.Add(ImageTagCatalog.Tag(ImageTagCatalog.Model, request.ModelDisplayName));

        // 3. The render's own facts win their axis: a declared tag on an axis the render itself states is the OLD
        //    render's value riding on a reload, and the fresh fact replaces it rather than sitting beside it — two
        //    model tags, two stances. A declared tag on an axis the render does NOT state (a hand-added pose tag on a
        //    reload whose recipe recorded no pose, a suite position, the source) survives: it is curation the render
        //    cannot restate, and dropping it is what lost an image's tags on a reload (reported 2026-11-18).
        var statedAxes = derived.Where(tag => tag is not null)
            .Select(tag => AxisOf(tag!))
            .Where(axis => axis is not null)
            .ToHashSet(StringComparer.Ordinal);
        var kept = declared.Where(tag => AxisOf(tag) is not { } axis || !statedAxes.Contains(axis));

        var tags = new List<string?>();
        tags.AddRange(kept);
        tags.AddRange(derived);
        return ImageTagCatalog.NormalizeAll(tags);
    }

    /// <summary>The axis a catalog tag belongs to — the prefix before the colon — or null for a tag with no axis.</summary>
    private static string? AxisOf(string tag)
    {
        var separator = tag.IndexOf(':');
        return separator <= 0 ? null : tag[..separator];
    }

    private static string? LastSegment(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var trimmed = key.Trim();
        var lastDot = trimmed.LastIndexOf('.');
        return lastDot >= 0 && lastDot < trimmed.Length - 1 ? trimmed[(lastDot + 1)..] : trimmed;
    }

    private static string Stem(string? fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
        // The version suffix of a catalogued LoRA ("…_v43exp") is not a word an operator searches for.
        return name;
    }
}
