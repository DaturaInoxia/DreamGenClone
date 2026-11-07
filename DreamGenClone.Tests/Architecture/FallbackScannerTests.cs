using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.Architecture;

public sealed class FallbackScannerTests
{
    private static bool HasHit(string source, string rule)
        => FallbackScanner.Scan("Test.cs", source).Any(h => h.Rule == rule);

    // F1: '??' not followed by 'throw'.
    [Theory]
    [InlineData("var x = y ?? 1;", true)]
    [InlineData("return a ?? b;", true)]
    [InlineData("x = y ?? default;", true)]
    [InlineData("var x = y ?? throw new InvalidOperationException();", false)]
    [InlineData("var x = \"a ?? b\";", false)]
    [InlineData("// x ?? 1", false)]
    public void F1_CoalescingNotFollowedByThrow(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F1"));

    // F2: '??='.
    [Theory]
    [InlineData("x ??= 1;", true)]
    [InlineData("_field ??= default;", true)]
    [InlineData("a.b ??= c;", true)]
    [InlineData("x ?? throw new InvalidOperationException();", false)]
    [InlineData("var x = \"a ??= b\";", false)]
    [InlineData("x = a ?? b;", false)]
    public void F2_CoalescingAssignment(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F2"));

    // F3: GetValueOrDefault(.
    [Theory]
    [InlineData("x.GetValueOrDefault();", true)]
    [InlineData("x.GetValueOrDefault(5);", true)]
    [InlineData("a.b.GetValueOrDefault(0m);", true)]
    [InlineData("x.Value;", false)]
    [InlineData("var s = \"GetValueOrDefault(\";", false)]
    [InlineData("GetValueOrDefaultSomething();", false)]
    public void F3_GetValueOrDefaultCall(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F3"));

    // F4: a catch block whose body contains no throw.
    [Theory]
    [InlineData("try { } catch { log(); }", true)]
    [InlineData("try { } catch (Exception ex) { log(ex); }", true)]
    [InlineData("try { } catch { }", true)]
    [InlineData("try { } catch (Exception) { throw; }", false)]
    [InlineData("try { } catch { throw new InvalidOperationException(); }", false)]
    [InlineData("try { } catch { log(); throw; }", false)]
    public void F4_CatchBlockWithoutThrow(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F4"));

    [Fact]
    public void F4_MultiLineCatchWithoutThrow_IsDetected()
    {
        const string source = "try\n{\n    work();\n}\ncatch (Exception ex)\n{\n    log(ex);\n}\n";
        Assert.True(HasHit(source, "F4"));
    }

    // F5: Math.Max/Min/Clamp with a numeric literal argument.
    [Theory]
    [InlineData("Math.Max(0, x);", true)]
    [InlineData("Math.Min(12, y);", true)]
    [InlineData("Math.Clamp(v, 0, 100);", true)]
    [InlineData("Math.Max(a, b);", false)]
    [InlineData("Math.Min(x, y);", false)]
    [InlineData("Math.Clamp(v, lo, hi);", false)]
    public void F5_MathClampWithNumericLiteral(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F5"));

    // F6: a conditional expression whose false branch is a numeric literal.
    [Theory]
    [InlineData("x ? y : 50.0;", true)]
    [InlineData("x ? y : 12)", true)]
    [InlineData("var z = a ? b : 0;", true)]
    [InlineData("Foo(count: 12);", false)]
    [InlineData("x ? y : z;", false)]
    [InlineData("int? n = 5;", false)]
    public void F6_ConditionalWithNumericFalseBranch(string source, bool expected)
        => Assert.Equal(expected, HasHit(source, "F6"));
}
