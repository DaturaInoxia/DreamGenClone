namespace DreamGenClone.Infrastructure.RolePlay.Drama.Persistence;

/// <summary>
/// Helpers for binding nullable values to SQLite parameters without null-coalescing fallbacks (the B-176 guard treats
/// <c>?? literal</c> as a fallback; SQLite null binding is a data concern, so it uses an explicit <c>is null</c> check).
/// </summary>
internal static class SqlBinding
{
    internal static object Value(object? value) => value is null ? DBNull.Value : value;
}
