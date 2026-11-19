using System.Text.Json;
using System.Text.Json.Serialization;
using DreamGenClone.Domain.ModelManager;

namespace DreamGenClone.Web.Application.ModelManager;

/// <summary>
/// Reads the Qwen-Image-2.1 artifacts and envelope out of a registered model's
/// <c>CapabilityQualificationsJson</c>.
/// </summary>
/// <remarks>
/// Strict and no-fallback, mirroring <see cref="PoseImageModelResolver"/> for FLUX: every value is a
/// configured Model Manager field, and a missing one fails fast naming the exact field. The 2.1 graph
/// loads a DiT, a Qwen3-VL text encoder and an RGBA VAE, so nothing here may be defaulted or guessed.
/// </remarks>
public static class QwenImage21ModelSettings
{
    /// <summary>The reference strategy a 2.1 generation model must declare and qualify.</summary>
    public const string ReferenceStrategy = "NativeMultiReference";

    /// <summary>
    /// The model's OWN acceptance limit on reference count, or <c>null</c> when it declares no passing
    /// <c>NativeMultiReference</c> qualification.
    ///
    /// Non-throwing ON PURPOSE, and this is not a fallback: it is LISTING data for a model picker, and the listing
    /// contract is that one malformed row must not take out every picker on the page. <c>null</c> means "this model
    /// declares no reference capacity", which is exactly true of a model with no native-reference route; a step that
    /// offers slots on such a model fails naming the missing configuration instead of guessing. The render path keeps
    /// using <see cref="Resolve"/>, which still fails fast on every field it needs.
    /// </summary>
    public static int? TryResolveReferenceCapacity(RegisteredModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        Qualification? qualification;
        try
        {
            qualification = ParseQualifications(model.CapabilityQualificationsJson).FirstOrDefault(entry =>
                string.Equals(entry.Strategy, ReferenceStrategy, StringComparison.OrdinalIgnoreCase)
                && entry.Qualified
                && !string.IsNullOrWhiteSpace(entry.ProofId));
        }
        catch (ModelResolutionException)
        {
            return null;
        }

        return qualification?.MaxReferences is { } maxReferences && maxReferences >= 1 ? maxReferences : null;
    }

    /// <summary>
    /// The DiT artifact this model's passing <c>NativeMultiReference</c> qualification was measured against, or
    /// <c>null</c> when it declares none.
    ///
    /// This is the ONLY honest join between a GENERATION row and its EDITOR row: the two rows carry different
    /// <c>ModelIdentifier</c>s on purpose (the editor row is a separate registration so the generation row stays in
    /// the composition pickers), but both name the same diffusion artifact — the generation row in its qualification,
    /// the editor row in its configured <c>ImageEditorDiffusionModel</c>. Artifact names are configured data, never
    /// inferred from one another, and this reader never throws: a model with no passing qualification simply has no
    /// artifact to pair on, which is a real answer rather than a listing failure.
    /// </summary>
    public static string? TryResolveQualifiedUnetName(RegisteredModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        try
        {
            var qualification = ParseQualifications(model.CapabilityQualificationsJson).FirstOrDefault(entry =>
                string.Equals(entry.Strategy, ReferenceStrategy, StringComparison.OrdinalIgnoreCase)
                && entry.Qualified
                && !string.IsNullOrWhiteSpace(entry.ProofId));
            return string.IsNullOrWhiteSpace(qualification?.UnetName) ? null : qualification!.UnetName!.Trim();
        }
        catch (ModelResolutionException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads ONLY the reference pixel budget from a model's NativeMultiReference qualification. Used by
    /// the 2.1 EDITOR row, whose artifacts live in the editor columns while its budget lives with the
    /// capability it was qualified for.
    /// </summary>
    public static int ResolveReferenceResolutionBudget(RegisteredModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return RequireResolutionBudget(FindQualification(model), model);
    }

    /// <summary>
    /// The reference pixel budget, or a fail-fast diagnostic. <b>Zero is a VALID value</b>, not a missing one:
    /// the live node's own tooltip for <c>TextEncodeQwenImage21.resolution</c> reads "0 keeps each reference at
    /// its own size, rounded to a multiple of 32" (verified against the host's /object_info 2026-09-25, and
    /// measured working at 6 references: 111 s vs 126 s at 1024, pose and identity intact). Rejecting it made
    /// the app refuse a capability the model has. A negative value is still refused, because it is meaningless.
    /// </summary>
    private static int RequireResolutionBudget(Qualification qualification, RegisteredModel model)
    {
        if (qualification.Resolution is not { } resolution)
        {
            throw new ModelResolutionException(
                $"Qwen-Image-2.1 'Resolution' (the reference pixel budget for TextEncodeQwenImage21) is missing from "
                + $"model '{model.DisplayName}' '{ReferenceStrategy}' qualification. Set 'Resolution' in Model Manager "
                + "(/model-manager): 0 keeps each reference at its own size, a positive number is a pixel budget.");
        }

        if (resolution < 0)
        {
            throw new ModelResolutionException(
                $"Qwen-Image-2.1 'Resolution' must be 0 (keep each reference at its own size) or a positive pixel "
                + $"budget, but model '{model.DisplayName}' has {resolution} in its '{ReferenceStrategy}' "
                + "qualification. Set 'Resolution' in Model Manager (/model-manager).");
        }

        return resolution;
    }

    public static QwenImage21Refs Resolve(RegisteredModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var qualification = FindQualification(model);

        var resolution = RequireResolutionBudget(qualification, model);

        if (qualification.MaxReferences is not { } maxReferences || maxReferences < 1)
        {
            throw new ModelResolutionException(
                $"Qwen-Image-2.1 'MaxReferences' must be at least 1, but model '{model.DisplayName}' has "
                + $"{qualification.MaxReferences?.ToString() ?? "none"} in its '{ReferenceStrategy}' qualification. "
                + "Set 'MaxReferences' in Model Manager (/model-manager).");
        }

        // The generation envelope is REQUIRED configuration, not a code default: a cfg that suits an SDXL
        // checkpoint (5) drives this cfg-1-distilled model out of distribution, which is exactly how the
        // 2026-09-24 blown-out render happened. Sampler/scheduler/steps are validated here so the graph can
        // never fall back to a value nobody qualified.
        if (qualification.Steps is not { } steps || steps < 1)
        {
            throw new ModelResolutionException(
                $"Qwen-Image-2.1 'Steps' must be at least 1 (published examples use 25-50), but model "
                + $"'{model.DisplayName}' has {qualification.Steps?.ToString() ?? "none"} in its '{ReferenceStrategy}' "
                + "qualification. Set 'Steps' in Model Manager (/model-manager).");
        }

        if (qualification.Cfg is not { } cfg || !double.IsFinite(cfg) || cfg <= 0)
        {
            throw new ModelResolutionException(
                $"Qwen-Image-2.1 'Cfg' must be a positive number (the official value is 1.0, where the negative "
                + $"prompt is inert), but model '{model.DisplayName}' has "
                + $"{qualification.Cfg?.ToString() ?? "none"} in its '{ReferenceStrategy}' qualification. Set 'Cfg' in "
                + "Model Manager (/model-manager). Do NOT copy an SDXL cfg such as 5 here.");
        }

        return new QwenImage21Refs(
            UnetName: Require(qualification.UnetName, "UnetName", model),
            TextEncoderName: Require(qualification.TextEncoderName, "TextEncoderName", model),
            VaeName: Require(qualification.VaeName, "VaeName", model),
            ResolutionBudget: resolution,
            MaxReferences: maxReferences,
            Steps: steps,
            Cfg: cfg,
            SamplerName: Require(qualification.SamplerName, "SamplerName", model),
            Scheduler: Require(qualification.Scheduler, "Scheduler", model));
    }

    private static string Require(string? value, string field, RegisteredModel model) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ModelResolutionException(
                $"Qwen-Image-2.1 qualification is missing '{field}' for model '{model.DisplayName}'. "
                + "Add it to the model's CapabilityQualificationsJson in Model Manager (/model-manager).")
            : value.Trim();

    /// <summary>The model's passing NativeMultiReference qualification, or a fail-fast diagnostic.</summary>
    private static Qualification FindQualification(RegisteredModel model)
    {
        var qualifications = ParseQualifications(model.CapabilityQualificationsJson);
        var qualification = qualifications.FirstOrDefault(entry =>
            string.Equals(entry.Strategy, ReferenceStrategy, StringComparison.OrdinalIgnoreCase)
            && entry.Qualified
            && !string.IsNullOrWhiteSpace(entry.ProofId));

        return qualification
            ?? throw new ModelResolutionException(
                $"Qwen-Image-2.1 model '{model.DisplayName}' has no passing '{ReferenceStrategy}' qualification. "
                + $"Add a qualified '{ReferenceStrategy}' entry to CapabilityQualificationsJson in Model Manager "
                + "(/model-manager): the 2.1 graph loads a diffusion model, a text encoder and a VAE, and cannot run "
                + "without each one.");
    }

    private static List<Qualification> ParseQualifications(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<Qualification>>(
                       string.IsNullOrWhiteSpace(json) ? "[]" : json,
                       SerializerOptions)
                   ?? [];
        }
        catch (JsonException exception)
        {
            throw new ModelResolutionException(
                $"CapabilityQualificationsJson is not valid JSON: {exception.Message}");
        }
    }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// The subset of a capability qualification entry 2.1 needs. Unknown members of an entry are
    /// ignored, which lets one array carry different fields per strategy (as the FLUX pose entry does).
    /// </summary>
    private sealed class Qualification
    {
        [JsonPropertyName("Strategy")] public string Strategy { get; set; } = string.Empty;
        [JsonPropertyName("Qualified")] public bool Qualified { get; set; }
        [JsonPropertyName("ProofId")] public string? ProofId { get; set; }
        [JsonPropertyName("UnetName")] public string? UnetName { get; set; }
        [JsonPropertyName("TextEncoderName")] public string? TextEncoderName { get; set; }
        [JsonPropertyName("VaeName")] public string? VaeName { get; set; }
        [JsonPropertyName("Resolution")] public int? Resolution { get; set; }
        [JsonPropertyName("MaxReferences")] public int? MaxReferences { get; set; }
        [JsonPropertyName("Steps")] public int? Steps { get; set; }
        [JsonPropertyName("Cfg")] public double? Cfg { get; set; }
        [JsonPropertyName("SamplerName")] public string? SamplerName { get; set; }
        [JsonPropertyName("Scheduler")] public string? Scheduler { get; set; }
    }
}
