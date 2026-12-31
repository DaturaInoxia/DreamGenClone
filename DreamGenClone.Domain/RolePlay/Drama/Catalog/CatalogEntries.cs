using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>One resolved catalog storylet: its entry id, pinned version, and typed payload (DATA-MODEL 3.2).</summary>
public sealed record StoryletEntry(string Id, int Version, Storylet Payload);

/// <summary>One resolved catalog arc recognizer: its entry id, pinned version, and typed payload (DATA-MODEL 3.2).</summary>
public sealed record ArcRecognizerEntry(string Id, int Version, ArcRecognizer Payload);

/// <summary>One resolved hard boundary rule (DATA-MODEL 3.2 <c>BoundaryRule</c>).</summary>
public sealed record BoundaryRuleEntry(string Id, BoundaryRule Payload);

/// <summary>One resolved fact type (DATA-MODEL 3.2 <c>FactType</c>).</summary>
public sealed record FactTypeEntry(string Id, FactType Payload);

/// <summary>One resolved tendency bundle; the payload carries no id, the entry does (DATA-MODEL 3.2 <c>TendencyBundle</c>).</summary>
public sealed record TendencyBundleEntry(string Id, TendencyBundle Payload);

/// <summary>One resolved drift rule; the payload carries no id, the entry does (DATA-MODEL 3.2 <c>DriftRule</c>).</summary>
public sealed record DriftRuleEntry(string Id, DriftRule Payload);

/// <summary>One resolved intensity rung; the payload's <c>rung</c> number is its id (DATA-MODEL 3.2 <c>IntensityRung</c>).</summary>
public sealed record IntensityRungEntry(int Rung, IntensityRung Payload);

/// <summary>One resolved reason definition (DATA-MODEL 3.2 <c>ReasonDefinition</c>); the payload carries no id, the entry does (D-618).</summary>
public sealed record ReasonDefinitionEntry(string Id, ReasonDefinition Payload);
