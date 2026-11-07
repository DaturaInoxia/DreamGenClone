namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>WritingStyle</c>: prose style directives.</summary>
public sealed record WritingStyle(
    IReadOnlyList<string> Directives,
    string Perspective,
    string Tense,
    IReadOnlyList<string> Avoid);
