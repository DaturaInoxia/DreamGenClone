using DreamGenClone.SessionHarness.V1;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.Harness;

public sealed class V1FixtureTests
{
    private static string FixturesDirectory()
        => Path.Combine(TestRepositoryRoot.Find(), "tools", "drama-v1", "fixtures");

    [Fact]
    public void AllFixtures_LoadAndValidate()
    {
        var cases = V1FixtureLoader.Load(FixturesDirectory());

        Assert.Equal(6, cases.Count);
        Assert.All(cases, c => Assert.NotEmpty(c.CaseId));
        Assert.All(cases, c => Assert.NotEmpty(c.Positions));
        Assert.All(cases, c => Assert.NotEmpty(c.JudgeRubric));
    }

    [Fact]
    public void NoFixture_LeaksALeakTermIntoThatPositionsOwnPrompt()
    {
        var cases = V1FixtureLoader.Load(FixturesDirectory());

        foreach (var v1Case in cases)
        {
            foreach (var position in v1Case.Positions)
            {
                var prompt = position.Prompt.System + "\n" + position.Prompt.User;
                foreach (var leakTerm in position.LeakTerms)
                {
                    Assert.DoesNotContain(leakTerm, prompt, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Fact]
    public void EveryPosition_DeclaresAConcreteStopCondition()
    {
        var cases = V1FixtureLoader.Load(FixturesDirectory());

        Assert.All(cases.SelectMany(c => c.Positions), p =>
            Assert.False(string.IsNullOrWhiteSpace(p.Contract.StopCondition), $"position '{p.AgentId}' stopCondition"));
    }
}
