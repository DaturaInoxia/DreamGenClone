namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>Vocabulary.entries</c>.</summary>
public sealed record VocabularyEntry(string Key, string Label, string Description);

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>Vocabulary</c>: a named tag list (sexual tags, attraction tags, agenda tags,
/// arc-direction lexicon, leak lexicon).
/// </summary>
public sealed record Vocabulary(string ListId, IReadOnlyList<VocabularyEntry> Entries);
