namespace DreamGenClone.Domain.ModelManager;

public enum ModelLifecycleStrategy
{
    Unknown = 0,
    ScheduledSinglePod = 1,
    AlwaysOnSeparateProvider = 2,
    ManagedDedicatedPod = 3
}

public sealed record ResolvedMultimodalModel(
    string ProviderId,
    string ModelId,
    string ProviderBaseUrl,
    string ChatCompletionsPath,
    string ReadinessPath,
    string ReadinessSuccessContractJson,
    int RequestTimeoutSeconds,
    int TransitionTimeoutSeconds,
    int TransitionMarginSeconds,
    string CredentialReference,
    string? ApiKeyEncrypted,
    string ModelIdentifier,
    string ProviderName,
    ImageContentPolicy ContentPolicy,
    ModelLifecycleStrategy LifecycleStrategy,
    int MaximumInputImages,
    long MaximumInputImageBytes,
    long MaximumInputImagePixels,
    int MaximumInputImageDimension,
    IReadOnlySet<string> AcceptedInputMediaTypes,
    long MaximumResponseBytes,
    int MaximumActiveRequests,
    int QueueCapacity,
    double Temperature,
    double TopP,
    int MaxTokens,
    string? RuntimeRevision,
    string? ArtifactRevision)
{
    /// <summary>
    /// When true the model row declares that its thinking/reasoning trace can be suppressed, and
    /// <see cref="ThinkingMode"/> decides whether it is.
    /// </summary>
    /// <remarks>
    /// Image-prompt compilation is a short strict-JSON task: a reasoning model that thinks first spends
    /// its whole <see cref="MaxTokens"/> budget on the trace and returns empty content (measured on
    /// Qwen3.5-9B under LM Studio, 2026-11-05: 256/512 tokens consumed by reasoning, contentLen=0).
    /// </remarks>
    public bool SupportsThinkingControl { get; init; }

    public ThinkingMode ThinkingMode { get; init; }
}