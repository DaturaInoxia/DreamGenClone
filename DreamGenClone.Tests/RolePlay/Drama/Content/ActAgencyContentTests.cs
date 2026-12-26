using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-443/D-467 (2026-12-19): the first safe other-initiated act. The wife is not the fixed initiator of the kiss: the
/// other man has his own action-authored kiss, and the wife is the target whose active state answers it. This is a
/// deliberately narrow step; the rest of the ladder's fixed-wife action content remains D-443 work.
/// </summary>
public sealed class ActAgencyContentTests
{
    [Fact]
    public void TheOtherMan_HasHisOwnKiss_AndTheWifeIsItsTarget()
    {
        var payload = Load("act.kiss.other");

        Assert.Equal("other", payload.Initiator.Role);
        Assert.Equal(["wife", "other"], payload.Roles.Select(role => role.Name));
        Assert.Contains("ladder", payload.Tags, StringComparer.Ordinal);
        Assert.Contains("agenda:pursue", payload.Tags, StringComparer.Ordinal);
        Assert.Empty(payload.Checks);
        Assert.Equal("1c", ActRungs.CodeOf(payload));
        Assert.Contains("His mouth on hers", payload.Contract.MustInclude[0], StringComparison.Ordinal);
        Assert.Contains("She is a willing participant", payload.Contract.MustInclude[1], StringComparison.Ordinal);
        Assert.Equal("agent(other).drive.pursuit", payload.Intention.Strength);
        Assert.Equal(AdvanceResponse.Act, AdvanceResponse.KindOf(payload));
        Assert.Equal(1, AdvanceResponse.BandOf(payload));

        // The wife's state answers this act; the synthetic target-response test lives in AdvanceResponseTests.
        Assert.Equal("wife", AdvanceResponse.TargetRoleOf(payload.Initiator.Role));
    }

    [Fact]
    public void TheOtherMan_HasHisOwnClothedTouch_AndTheWifeIsItsTarget()
    {
        var payload = Load("act.touch.clothed.other");

        Assert.Equal("other", payload.Initiator.Role);
        Assert.Contains("ladder", payload.Tags, StringComparer.Ordinal);
        Assert.Equal("1f", ActRungs.CodeOf(payload));
        Assert.Contains("His hands on her", payload.Contract.MustInclude[0], StringComparison.Ordinal);
        Assert.Contains("her hand does not take him in hand", payload.Contract.MustInclude[0], StringComparison.Ordinal);
        Assert.Equal(AdvanceResponse.Act, AdvanceResponse.KindOf(payload));
        Assert.Equal(1, AdvanceResponse.BandOf(payload));
    }

    [Fact]
    public void TheWifeKiss_RemainsHerOwnAction()
    {
        var payload = Load("act.kiss");

        Assert.Equal("wife", payload.Initiator.Role);
        Assert.Contains("Her mouth on his", payload.Contract.MustInclude[0], StringComparison.Ordinal);
    }

    [Fact]
    public void EveryWifeInitiatedAct_AndEveryRegister_HasAnActorAuthoredOtherCounterpart()
    {
        var all = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(
                     Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet"),
                     "act.*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            if (entry.Kind != CatalogKinds.Storylet)
            {
                continue;
            }

            if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is Storylet storylet)
            {
                all[entry.EntryId] = storylet;
            }
        }

        var registerSuffixes = new[] { ".hesitant", ".hungry", ".performative" };
        var bases = all.Keys.Where(id => !registerSuffixes.Any(suffix => id.EndsWith(suffix, StringComparison.Ordinal))).ToList();
        Assert.Contains(bases, id => all[id].Initiator.Role == "wife");
        Assert.Contains(bases, id => all[id].Initiator.Role == "other");

        var special = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["act.manual.him"] = "act.manual.her",
            ["act.oral.him"] = "act.oral.her",
        };

        foreach (var baseId in bases)
        {
            var basePayload = all[baseId];
            var counterpart = special.TryGetValue(baseId, out var mapped)
                ? mapped
                : baseId + ".other";

            if (basePayload.Initiator.Role == "other")
            {
                foreach (var suffix in registerSuffixes)
                {
                    Assert.True(all.ContainsKey(baseId + suffix), baseId + suffix);
                    Assert.Equal("other", all[baseId + suffix].Initiator.Role);
                }

                continue;
            }

            // Group acts are multi-participant shapes (wife + other + other2), not the one-wife/one-other pair the
            // counterpart policy is about; their cast is authored in the group act itself.
            if (basePayload.Tags.Contains("content:group", StringComparer.Ordinal))
            {
                continue;
            }

            Assert.Equal("wife", basePayload.Initiator.Role);
            Assert.True(all.ContainsKey(counterpart), "missing other-man counterpart for " + baseId);
            Assert.Equal("other", all[counterpart].Initiator.Role);
            foreach (var suffix in registerSuffixes)
            {
                Assert.True(all.ContainsKey(baseId + suffix), baseId + suffix);
                Assert.Equal("wife", all[baseId + suffix].Initiator.Role);
                Assert.True(all.ContainsKey(counterpart + suffix), counterpart + suffix);
                Assert.Equal("other", all[counterpart + suffix].Initiator.Role);
            }
        }
    }

    [Fact]
    public void EveryOtherInitiatedAct_NamesTheOtherManAsTheActiveActor()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var file in Directory.GetFiles(directory, "*.md"))
        {
            var payload = Load(Path.GetFileNameWithoutExtension(file));
            if (payload.Initiator?.Role != "other")
            {
                continue;
            }

            Assert.DoesNotContain("herself", payload.BetrayalWhat ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("against him", payload.BetrayalWhat ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void EveryOtherInitiatedGrind_DoesNotUseTheWifesHipsAsTheActiveBody()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        foreach (var file in Directory.GetFiles(directory, "act.grind.*.other*.md"))
        {
            var payload = Load(Path.GetFileNameWithoutExtension(file));
            Assert.Equal("other", payload.Initiator?.Role);
            Assert.DoesNotContain(
                "her hips pushed into his",
                payload.Mechanics?.Body ?? string.Empty,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheOverheardFact_TellsExtractionWhoseNameWasSpoken()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType", "overheard.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = Assert.IsType<FactType>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        Assert.Contains("name the person the name belongs to", payload.ExtractionHint, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Ken's name", payload.ExtractionHint, StringComparison.Ordinal);
    }

    private static Storylet Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
