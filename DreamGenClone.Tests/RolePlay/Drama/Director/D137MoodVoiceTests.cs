using System.Text.RegularExpressions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-137 (2026-12-01): the prompt's mood lines are per-agent, named, and in that agent's own voice.
/// <para>
/// The measured defect: <see cref="AffectMood"/> rendered every bound agent's state through sentences hard-coded for the
/// wife, under a "HER STATE RIGHT NOW" heading. Session `9373e52d` s8 told the scene writer KEN's state as "Nothing has
/// started in her body - she is cold to it so far"; s6 rendered DEAN as "She is warm and getting warmer". The voice was
/// not the only problem: the line carried no name, so even a correct line could not be attributed.
/// </para>
/// <para>
/// These tests pin the operator's requirement: feminine for the wife, masculine for the husband and every other man,
/// a pronoun-free neutral form for a role whose sex is undeclared (a background guest), every line prefixed with the
/// display name, and no digits anywhere (D-064 part 5's property).
/// </para>
/// </summary>
public sealed class D137MoodVoiceTests
{
    private static readonly Regex MalePronouns = new(@"\b(he|him|his|himself)\b", RegexOptions.IgnoreCase);
    private static readonly Regex FemalePronouns = new(@"\b(she|her|hers|herself)\b", RegexOptions.IgnoreCase);

    /// <summary>The wife's line keeps her voice and gains her name.</summary>
    [Fact]
    public void WifeLine_IsFeminine_AndNamed()
    {
        var line = AffectMood.Line(MoodAgent("Becky", DramaRoles.Wife, arousal: 80m, tension: 70m, thrill: 70m));

        Assert.StartsWith("Becky: ", line, StringComparison.Ordinal);
        Assert.Contains("She is turned on past hiding it", line, StringComparison.Ordinal);
        Assert.Contains("wet", line, StringComparison.Ordinal);
        Assert.DoesNotMatch(MalePronouns, line);
    }

    /// <summary>
    /// The defect itself: the husband's line used to be the wife's, so "she is cold to it" described a man. Now it is
    /// named and masculine, and no feminine pronoun can appear anywhere in it.
    /// </summary>
    [Fact]
    public void HusbandLine_IsMasculine_AndNeverTheWifesVoice()
    {
        var line = AffectMood.Line(MoodAgent("Ken", DramaRoles.Husband, arousal: 80m, tension: 70m, thrill: 70m));

        Assert.StartsWith("Ken: ", line, StringComparison.Ordinal);
        Assert.Contains("He is turned on past hiding it", line, StringComparison.Ordinal);
        Assert.Contains("hard", line, StringComparison.Ordinal);
        Assert.DoesNotContain("wet", line, StringComparison.Ordinal);
        Assert.DoesNotMatch(FemalePronouns, line);
    }

    /// <summary>Every other man in the pool is male, including the second slot (`other2`).</summary>
    [Theory]
    [InlineData("other")]
    [InlineData("other2")]
    public void EveryOtherMan_IsMasculine(string role)
    {
        var line = AffectMood.Line(MoodAgent("Dean", role, arousal: 40m, tension: 40m, thrill: 10m));

        Assert.StartsWith("Dean: ", line, StringComparison.Ordinal);
        Assert.Contains("He is warm and getting warmer", line, StringComparison.Ordinal);
        Assert.DoesNotMatch(FemalePronouns, line);
    }

    /// <summary>
    /// A background extra's role declares no sex, so the line uses no pronoun at all rather than guessing one. This is the
    /// one voice that deliberately does NOT sound like a person: it describes the state without asserting who they are.
    /// </summary>
    [Fact]
    public void BackgroundGuestLine_IsPronounFree()
    {
        var line = AffectMood.Line(MoodAgent("Graham", "background", arousal: 80m, tension: 70m, thrill: 70m));

        Assert.StartsWith("Graham: ", line, StringComparison.Ordinal);
        Assert.Contains("Turned on past hiding it", line, StringComparison.Ordinal);
        Assert.DoesNotMatch(MalePronouns, line);
        Assert.DoesNotMatch(FemalePronouns, line);
    }

    /// <summary>
    /// The composer the scene prompt actually calls: one line per BOUND agent (never for somebody off the page), each
    /// named after its own display name, each voiced by its own role, none carrying a digit.
    /// </summary>
    [Fact]
    public void Notes_DescribesEveryBoundAgentOnce_InItsOwnVoice_WithoutDigits()
    {
        var state = DramaFixtures.State(
            agents:
            [
                MoodAgent("Becky", DramaRoles.Wife, arousal: 80m, tension: 70m, thrill: 70m),
                MoodAgent("Ken", DramaRoles.Husband, arousal: 70m, tension: 60m, thrill: 10m),
                MoodAgent("Dean", DramaRoles.Other, arousal: 40m, tension: 40m, thrill: 40m),
                MoodAgent("Graham", "background", arousal: 20m, tension: 10m, thrill: 10m),
                MoodAgent("Unbound", "background", arousal: 90m, tension: 90m, thrill: 90m),
            ]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "Becky",
            ["husband"] = "Ken",
            // Two role slots bound to the same man must not describe him twice.
            ["other"] = "Dean",
            ["other-second"] = "Dean",
            ["guest"] = "Graham",
        };

        var notes = AffectMood.Notes(state, bindings);

        Assert.Equal(["Becky", "Dean", "Graham", "Ken"], notes.Keys.ToArray());
        Assert.StartsWith("Becky: She is", notes["Becky"], StringComparison.Ordinal);
        Assert.StartsWith("Ken: He is", notes["Ken"], StringComparison.Ordinal);
        Assert.StartsWith("Dean: He is", notes["Dean"], StringComparison.Ordinal);
        Assert.StartsWith("Graham: ", notes["Graham"], StringComparison.Ordinal);
        Assert.All(notes.Values, line => Assert.DoesNotMatch(@"\d", line));
        Assert.DoesNotContain("Unbound", notes.Keys);
    }

    /// <summary>
    /// P5 — the operator path. One real step through the real orchestrator and the shared scene prompt it sends: the
    /// mood section must be neutral-headed and every line in it must be NAMED, so the writer can never again be handed an
    /// unattributed "she is cold to it" about somebody else. The fixture cast is Becky (wife), Ken (husband), Dean (other)
    /// and a background guest, all in the living room.
    /// </summary>
    [Fact]
    public async Task RealStep_ScenePrompt_NamesEachBoundAgent_InItsOwnVoice()
    {
        await using var harness = await FirstRunFixture.CreateAsync();
        var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(FirstRunFixture.SessionId));
        Assert.True(step.Status != DramaStepStatus.Failed, step.FailureCode + ": " + step.FailureMessage);

        var scene = harness.Completion.Requests
            .Select(request => request.System + "\n" + request.User)
            .FirstOrDefault(text => text.Contains("## STATE RIGHT NOW", StringComparison.Ordinal));
        Assert.NotNull(scene);
        Assert.DoesNotContain("HER STATE RIGHT NOW", scene, StringComparison.Ordinal);

        // Every line in the section is "<Name>: <state>" — never a bare sentence floating under a heading. (The
        // fixture's display names are its agent ids, so the name is not necessarily capitalised.)
        var section = scene!.Split("## STATE RIGHT NOW", StringSplitOptions.None)[1];
        section = section.Split("\n## ", StringSplitOptions.None)[0];
        var lines = section.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.Matches(@"^[A-Za-z][^:]*: [A-Z]", line));

        // The husband and the wife are both on the page, and each is described in his/her own voice.
        Assert.Contains(lines, line => line.StartsWith("ken: He is ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("becky: She is ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("dean: He is ", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("ken: She is ", StringComparison.Ordinal));
    }

    private static AgentRuntime MoodAgent(string id, string role, decimal arousal, decimal tension, decimal thrill)
    {
        var agent = DramaFixtures.Agent(id, role, arousal: arousal);
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["affect.arousal"] = arousal,
            ["affect.tension"] = tension,
            ["affect.thrill"] = thrill,
        };
        return agent with { Dims = dims };
    }
}
