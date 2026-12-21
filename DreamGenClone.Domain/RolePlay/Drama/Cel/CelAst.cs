namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>B-170 DATA-MODEL section 5.2: the CEL abstract syntax tree. Pure domain value types.</summary>
public abstract record CelExpression;

public sealed record CelNumber(decimal Value) : CelExpression;

public sealed record CelString(string Value) : CelExpression;

public sealed record CelBool(bool Value) : CelExpression;

public sealed record CelIdentifier(string Name) : CelExpression;

/// <summary>A function call: <c>Target(args)</c>, where the target is an identifier or a member path.</summary>
public sealed record CelCall(CelExpression Target, IReadOnlyList<CelArgument> Arguments) : CelExpression;

/// <summary>A member access: <c>Target.Name</c> (a path segment).</summary>
public sealed record CelMember(CelExpression Target, string Name) : CelExpression;

/// <summary>Unary <c>not</c> or <c>-</c>.</summary>
public sealed record CelUnary(string Operator, CelExpression Operand) : CelExpression;

/// <summary>Binary <c>or / and / == / != / &lt; / &lt;= / &gt; / &gt;= / in / + / - / * / /</c>.</summary>
public sealed record CelBinary(CelExpression Left, string Operator, CelExpression Right) : CelExpression;

/// <summary>Ternary <c>cond ? whenTrue : whenFalse</c>.</summary>
public sealed record CelConditional(CelExpression Condition, CelExpression WhenTrue, CelExpression WhenFalse) : CelExpression;

public sealed record CelList(IReadOnlyList<CelExpression> Items) : CelExpression;

public sealed record CelObject(IReadOnlyList<CelObjectField> Fields) : CelExpression;

/// <summary>An optional-named call argument (<c>name: value</c> or a bare <c>value</c>).</summary>
public sealed record CelArgument(string? Name, CelExpression Value);

public sealed record CelObjectField(string Name, CelExpression Value);
