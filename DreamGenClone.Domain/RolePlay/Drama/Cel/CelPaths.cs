namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>
/// Internal helper shared by the type checker, evaluator, and effects executor: flattens a member/call chain into its
/// path root (identifier name), the root's call arguments (if the root is called), and its member segments (each with
/// the member's own call arguments when present). Pure; returns null when the expression is not a path-like chain.
/// </summary>
internal static class CelPaths
{
    internal sealed record Segment(string Name, IReadOnlyList<CelArgument>? CallArgs);

    internal sealed record Resolved(string Root, IReadOnlyList<CelArgument>? RootArgs, List<Segment> Members)
    {
        public string DottedPath => string.Join('.', Members.Select(m => m.Name));

        public IReadOnlyList<string> MemberNames => Members.Select(m => m.Name).ToList();
    }

    internal static Resolved? Flatten(CelExpression expression)
    {
        switch (expression)
        {
            case CelIdentifier id:
                return new Resolved(id.Name, null, []);

            case CelCall call when call.Target is CelIdentifier root:
                return new Resolved(root.Name, call.Arguments, []);

            case CelMember member:
            {
                var parent = Flatten(member.Target);
                if (parent is null)
                {
                    return null;
                }

                parent.Members.Add(new Segment(member.Name, null));
                return parent;
            }

            case CelCall call when call.Target is CelMember target:
            {
                var parent = Flatten(target);
                if (parent is null || parent.Members.Count == 0)
                {
                    return null;
                }

                var index = parent.Members.Count - 1;
                parent.Members[index] = parent.Members[index] with { CallArgs = call.Arguments };
                return parent;
            }

            default:
                return null;
        }
    }
}
