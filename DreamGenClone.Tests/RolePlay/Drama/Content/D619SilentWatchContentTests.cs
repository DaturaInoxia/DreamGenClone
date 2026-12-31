using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-619 content pins: the watch is silent, <c>asked</c> is engine-owned, a lie does not inform its target, and every
/// active origin carries a public writer note (at minimum the two Party origins).
/// </summary>
public sealed class D619SilentWatchContentTests
{
    private const string NoQuestionClause =
        "a question, accusation, confrontation or spoken challenge to her about what he noticed";

    [Fact]
    public void HusbandWatchful_IsASilentWatch_OnBothBranches_AndKeepsItsCheck()
    {
        var storylet = Load<Storylet>(CatalogKinds.Storylet, "husband.watchful");

        Assert.Contains(NoQuestionClause, storylet.Contract.MustNot);
        Assert.Empty(storylet.Contract.MustInclude);
        Assert.Empty(storylet.Effects);

        var check = Assert.Single(storylet.Checks);
        Assert.Equal(OutcomeClass.Perception, check.Class);
        Assert.Equal("husband", check.SubjectRole);
        Assert.Equal(
            "clamp((agent(husband).disposition.perceptiveness / 100) * (agent(husband).disposition.attentiveness / 100), 0, 1)",
            check.Propensity);

        var lands = Assert.Single(check.Outcomes, outcome => outcome.Id == "lands");
        Assert.Contains(
            "He notices and keeps it to himself; he does not ask her, accuse her or put his suspicion into words.",
            lands.Contract.MustInclude);
        Assert.Contains("fact('noticed', {a: husband, b: wife}, channel: 'Private')", lands.Effects);
        Assert.Contains("add(agent(husband).affect.tension, 2)", lands.Effects);

        var fallsFlat = Assert.Single(check.Outcomes, outcome => outcome.Id == "falls-flat");
        Assert.Contains(NoQuestionClause, fallsFlat.Contract.MustNot);

        // The watch owns no question, lie or courtship fact: those belong to their own storylets.
        var effects = lands.Effects.Concat(fallsFlat.Effects).Concat(storylet.Effects).ToList();
        Assert.DoesNotContain(effects, effect => effect.Contains("fact('asked'", StringComparison.Ordinal));
        Assert.DoesNotContain(effects, effect => effect.Contains("fact('lied'", StringComparison.Ordinal));
        Assert.DoesNotContain(effects, effect => effect.Contains("fact('courted'", StringComparison.Ordinal));
    }

    [Fact]
    public void Asked_IsEngineOwned_NeverExtracted_AndKeepsItsTargetBelief()
    {
        var asked = Load<FactType>(CatalogKinds.FactType, "asked");

        Assert.StartsWith("Never extracted.", asked.ExtractionHint, StringComparison.Ordinal);
        var influence = Assert.Single(asked.Influence);
        Assert.Equal("b", influence.Perceiver);

        // The real question storylet is the owner and writes it with the canonical husband -> wife pair.
        var question = Load<Storylet>(CatalogKinds.Storylet, "discovery.the-question");
        Assert.Contains("fact('asked', {a: husband, b: wife}, channel: 'Public')", question.Effects);
    }

    [Fact]
    public void Lied_RecordsTheLie_ButDoesNotInformItsTarget()
    {
        var lied = Load<FactType>(CatalogKinds.FactType, "lied");

        Assert.Empty(lied.Influence);
        Assert.Equal(OutcomeClass.Disclosure, lied.OutcomeClass);
    }

    [Fact]
    public void EveryActiveOrigin_HasAWriterNote_AndTheTwoPartyOriginsCarryTheRequiredNotes()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "OriginType");
        var origins = new SortedDictionary<string, (string Title, OriginType Payload)>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<OriginType>(
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            origins[entry.EntryId] = (entry.Title, payload);
        }

        Assert.Equal(15, origins.Count);
        foreach (var (entryId, (_, payload)) in origins)
        {
            Assert.False(
                string.IsNullOrWhiteSpace(payload.WriterNote),
                $"OriginType '{entryId}' has no public writer note.");
            Assert.DoesNotContain("B-193", payload.WriterNote!, StringComparison.Ordinal);
        }

        Assert.Equal(
            "They have known each other for years \u2014 an old friendship, not a first meeting.",
            origins["origin.wife-friend"].Payload.WriterNote);
        Assert.Equal(
            "They are friends through the husband's own circle \u2014 they already know each other; do not stage a first introduction.",
            origins["origin.friends-husband"].Payload.WriterNote);
    }

    private static T Load<T>(string kind, string entryId)
        where T : class
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", kind, entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<T>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
