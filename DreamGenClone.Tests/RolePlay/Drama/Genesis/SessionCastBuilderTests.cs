using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67; DQ-1, DQ-14=A, DQ-15=B, DQ-18=A): pure Domain tests for
/// <see cref="SessionCastBuilder"/>.
/// </summary>
public sealed class SessionCastBuilderTests
{
    private const string SamId = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string MarcusId = "7a1d5e21-8b42-4f93-a9a2-5d198a3c4e77";
    private const string AlexId = "9c3f1120-2e4d-4c88-b4a1-1b7c9e6d2f04";
    private const string SecondaryOrigin = "origin.wife-friend";

    [Fact]
    public void AddOtherMan_SecondAndThirdOtherMen_UpdatesCastCanonicalPairsAndStartPresenceWithoutMutatingInput()
    {
        var original = SetupWithRooms(maxOtherMen: 3);
        var originalCastCount = original.Cast.Count;
        var originalPairCount = original.Pairs.Count;
        var originalPresenceCount = original.StartPresence.Count;

        var originsForSam = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [GenesisTestData.Becky] = GenesisTestData.OriginPreset,
            [GenesisTestData.Ken] = SecondaryOrigin,
            [GenesisTestData.Dean] = null,
        };
        var allowedOrigins = new HashSet<string>(StringComparer.Ordinal)
        {
            GenesisTestData.OriginPreset,
            SecondaryOrigin,
        };

        var withSam = SessionCastBuilder.AddOtherMan(
            original,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "garden", originsForSam),
            GenesisTestData.ScenarioId,
            allowedOrigins);

        // Input setup must remain completely untouched (pure builder).
        Assert.Equal(originalCastCount, original.Cast.Count);
        Assert.Equal(originalPairCount, original.Pairs.Count);
        Assert.Equal(originalPresenceCount, original.StartPresence.Count);
        Assert.DoesNotContain(original.Cast, member => member.AgentId == SamId);

        // Cast updated with Sam as principal Other.
        var samMember = Assert.Single(withSam.Cast, member => member.AgentId == SamId);
        Assert.Equal(DramaRoles.Other, samMember.Role);
        Assert.True(samMember.Principal);
        Assert.Equal("Sam", samMember.DisplayName);
        Assert.Equal("char.sam", samMember.CharacterDefinitionId);

        // StartPresence updated with explicit room.
        var samPresence = Assert.Single(withSam.StartPresence, presence => presence.AgentId == SamId);
        Assert.Equal("garden", samPresence.LocationId);

        // DQ-18=A: ONE canonical PairDefinition per required partner (wife, husband, existing other Dean) — no reverse duplicates!
        Assert.Equal(originalPairCount + 3, withSam.Pairs.Count);
        AssertCanonicalPair(withSam, GenesisTestData.Becky, SamId, GenesisTestData.OriginPreset);
        AssertCanonicalPair(withSam, GenesisTestData.Ken, SamId, SecondaryOrigin);
        AssertCanonicalPair(withSam, GenesisTestData.Dean, SamId, null);
        // Order: wife first, then husband, then existing other men.
        var addedForSam = withSam.Pairs.Skip(originalPairCount).Select(pair => pair.A).ToList();
        Assert.Equal([GenesisTestData.Becky, GenesisTestData.Ken, GenesisTestData.Dean], addedForSam);
        Assert.Empty(ScenarioSetupReferences.FindDanglingReferences(withSam));

        // Adding a 3rd other man (Marcus) creates 4 canonical pairs (wife, husband, Dean, AND Sam!).
        var withMarcus = SessionCastBuilder.AddOtherMan(
            withSam,
            new SessionOtherManAddition(MarcusId, "Marcus", "char.marcus", "living-room"),
            GenesisTestData.ScenarioId,
            allowedOrigins);

        Assert.Equal(3, withMarcus.Cast.Count(member => DramaRoles.IsOtherMan(member.Role)));
        Assert.Equal(withSam.Pairs.Count + 4, withMarcus.Pairs.Count);
        AssertCanonicalPair(withMarcus, GenesisTestData.Becky, MarcusId, null);
        AssertCanonicalPair(withMarcus, GenesisTestData.Ken, MarcusId, null);
        AssertCanonicalPair(withMarcus, GenesisTestData.Dean, MarcusId, null);
        AssertCanonicalPair(withMarcus, SamId, MarcusId, null);
        var addedForMarcus = withMarcus.Pairs.Skip(withSam.Pairs.Count).Select(pair => pair.A).ToList();
        Assert.Equal([GenesisTestData.Becky, GenesisTestData.Ken, GenesisTestData.Dean, SamId], addedForMarcus);

        // No duplicate unordered pairs anywhere (no (A, B) + (B, A) duplication).
        var unorderedKeys = withMarcus.Pairs.Select(pair => GenesisCollections.OrderedKey(pair.A, pair.B)).ToList();
        Assert.Equal(unorderedKeys.Count, unorderedKeys.Distinct(StringComparer.Ordinal).Count());
        Assert.Empty(ScenarioSetupReferences.FindDanglingReferences(withMarcus));
    }

    [Fact]
    public void RequiredPairPartners_SortsWifeFirstThenHusbandThenExistingOtherMenRegardlessOfCastOrder()
    {
        var baseSetup = SetupWithRooms(maxOtherMen: 3);
        var becky = baseSetup.Cast.Single(m => m.AgentId == GenesisTestData.Becky);
        var ken = baseSetup.Cast.Single(m => m.AgentId == GenesisTestData.Ken);
        var dean = baseSetup.Cast.Single(m => m.AgentId == GenesisTestData.Dean);
        var host = baseSetup.Cast.Single(m => m.AgentId == GenesisTestData.Host);

        // Put other man and husband BEFORE wife in Cast.
        var scrambled = baseSetup with
        {
            Cast = [dean, host, ken, becky],
        };

        var partners = SessionCastBuilder.RequiredPairPartners(scrambled);
        Assert.Equal([GenesisTestData.Becky, GenesisTestData.Ken, GenesisTestData.Dean], partners.Select(p => p.AgentId).ToList());
    }

    [Fact]
    public void AddOtherMan_WithoutHusbandInCast_GeneratesWifeAndExistingOtherCanonicalPairsOnly()
    {
        var baseSetup = SetupWithRooms(maxOtherMen: 2);
        var noHusband = baseSetup with
        {
            Cast = baseSetup.Cast.Where(member => member.AgentId != GenesisTestData.Ken).ToList(),
            Couples = [],
            StartPresence = baseSetup.StartPresence.Where(p => p.AgentId != GenesisTestData.Ken).ToList(),
        };

        var updated = SessionCastBuilder.AddOtherMan(
            noHusband,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "living-room"));

        Assert.Equal(noHusband.Pairs.Count + 2, updated.Pairs.Count);
        AssertCanonicalPair(updated, GenesisTestData.Becky, SamId, null);
        AssertCanonicalPair(updated, GenesisTestData.Dean, SamId, null);
        Assert.DoesNotContain(updated.Pairs, pair => pair.A == GenesisTestData.Ken || pair.B == GenesisTestData.Ken);
        Assert.Empty(ScenarioSetupReferences.FindDanglingReferences(updated));
    }

    [Fact]
    public void AddOtherMan_ExceedingMaxOtherMen_FailsDramaCfg002NamingEveryCastIdWithoutTruncating()
    {
        var setup = SetupWithRooms(maxOtherMen: 2);
        var withSam = SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "living-room"));

        var ex = Assert.Throws<DramaConfigurationException>(() => SessionCastBuilder.AddOtherMan(
            withSam,
            new SessionOtherManAddition(MarcusId, "Marcus", "char.marcus", "garden"),
            GenesisTestData.ScenarioId));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains(GenesisTestData.Dean, ex.Message, StringComparison.Ordinal);
        Assert.Contains(SamId, ex.Message, StringComparison.Ordinal);
        Assert.Contains(MarcusId, ex.Message, StringComparison.Ordinal);
        Assert.Contains("not truncated", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddOtherMan_RejectsDuplicateInvalidLocationAndUnknownOriginWithDramaCfg002()
    {
        var setup = SetupWithRooms(maxOtherMen: 3);

        var duplicateEx = Assert.Throws<DramaConfigurationException>(() => SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(GenesisTestData.Dean, "Dean", "char.dean", "living-room")));
        Assert.Equal("DRAMA-CFG-002", duplicateEx.Code);
        Assert.Contains(GenesisTestData.Dean, duplicateEx.Message, StringComparison.Ordinal);

        var badRoomEx = Assert.Throws<DramaConfigurationException>(() => SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "no-such-room")));
        Assert.Equal("DRAMA-CFG-002", badRoomEx.Code);
        Assert.Contains("startLocationId", badRoomEx.Message, StringComparison.Ordinal);
        Assert.Contains("no-such-room", badRoomEx.Message, StringComparison.Ordinal);

        var badOriginEx = Assert.Throws<DramaConfigurationException>(() => SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(
                SamId,
                "Sam",
                "char.sam",
                "living-room",
                new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    [GenesisTestData.Becky] = "origin.does-not-exist",
                }),
            GenesisTestData.ScenarioId,
            new HashSet<string>(StringComparer.Ordinal) { GenesisTestData.OriginPreset }));
        Assert.Equal("DRAMA-CFG-002", badOriginEx.Code);
        Assert.Contains("origin.does-not-exist", badOriginEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoveOtherMan_StripsCastDanglingPairsAndPresenceWithoutMutatingInput()
    {
        var setup = SetupWithRooms(maxOtherMen: 3);
        var withSam = SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "garden"));
        var withMarcus = SessionCastBuilder.AddOtherMan(
            withSam,
            new SessionOtherManAddition(MarcusId, "Marcus", "char.marcus", "living-room"));

        var removed = SessionCastBuilder.RemoveOtherMan(withMarcus, SamId, personaAgentId: GenesisTestData.Ken);

        // Input untouched.
        Assert.Contains(withMarcus.Cast, member => member.AgentId == SamId);
        Assert.Contains(withMarcus.Pairs, pair => pair.A == SamId || pair.B == SamId);
        Assert.Contains(withMarcus.StartPresence, presence => presence.AgentId == SamId);

        // Sam stripped cleanly from Cast, Pairs, StartPresence; Dean & Marcus remain intact.
        Assert.DoesNotContain(removed.Cast, member => member.AgentId == SamId);
        Assert.DoesNotContain(removed.Pairs, pair => pair.A == SamId || pair.B == SamId);
        Assert.DoesNotContain(removed.StartPresence, presence => presence.AgentId == SamId);
        Assert.Contains(removed.Cast, member => member.AgentId == GenesisTestData.Dean);
        Assert.Contains(removed.Cast, member => member.AgentId == MarcusId);
        AssertCanonicalPair(removed, GenesisTestData.Dean, MarcusId, null);
        Assert.Empty(ScenarioSetupReferences.FindDanglingReferences(removed));
    }

    [Theory]
    [InlineData(GenesisTestData.Becky)]
    [InlineData(GenesisTestData.Ken)]
    [InlineData(GenesisTestData.Host)]
    public void RemoveOtherMan_ProtectedNonOtherRoles_FailDramaCfg002(string protectedAgentId)
    {
        var setup = SetupWithRooms(maxOtherMen: 2);
        var withSam = SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "living-room"));

        var ex = Assert.Throws<DramaConfigurationException>(
            () => SessionCastBuilder.RemoveOtherMan(withSam, protectedAgentId));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains(protectedAgentId, ex.Message, StringComparison.Ordinal);
        Assert.Contains("protected role", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RemoveOtherMan_BelowMinimumOneOtherMan_FailsDramaCfg002PerDq15B()
    {
        var setup = SetupWithRooms(maxOtherMen: 2);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => SessionCastBuilder.RemoveOtherMan(setup, GenesisTestData.Dean));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("DQ-15=B", ex.Message, StringComparison.Ordinal);
        Assert.Contains(GenesisTestData.Dean, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoveOtherMan_PinnedPersona_FailsDramaCfg002WithoutSilentlySwitchingPersona()
    {
        var setup = SetupWithRooms(maxOtherMen: 2);
        var withSam = SessionCastBuilder.AddOtherMan(
            setup,
            new SessionOtherManAddition(SamId, "Sam", "char.sam", "living-room"));

        var ex = Assert.Throws<DramaConfigurationException>(
            () => SessionCastBuilder.RemoveOtherMan(withSam, SamId, personaAgentId: SamId));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("persona", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(SamId, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddOtherMan_BlankRequiredFieldsOrMissingAgentOnRemove_FailDramaCfg002()
    {
        var setup = SetupWithRooms(maxOtherMen: 2);

        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() =>
            SessionCastBuilder.AddOtherMan(setup, new SessionOtherManAddition(" ", "Sam", "char.sam", "living-room"))).Code);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() =>
            SessionCastBuilder.AddOtherMan(setup, new SessionOtherManAddition(AlexId, " ", "char.alex", "living-room"))).Code);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() =>
            SessionCastBuilder.AddOtherMan(setup, new SessionOtherManAddition(AlexId, "Alex", " ", "living-room"))).Code);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() =>
            SessionCastBuilder.RemoveOtherMan(setup, "not-in-cast")).Code);
    }

    private static ScenarioSetup SetupWithRooms(int maxOtherMen)
    {
        var baseSetup = GenesisTestData.Setup();
        var garden = baseSetup.Locations[0] with { Id = "garden", Label = "Garden" };
        return baseSetup with
        {
            Locations = [baseSetup.Locations[0], garden],
            MaxOtherMen = maxOtherMen,
        };
    }

    private static void AssertCanonicalPair(ScenarioSetup setup, string a, string b, string? expectedOrigin)
    {
        var match = Assert.Single(setup.Pairs, pair => pair.A == a && pair.B == b);
        Assert.Equal(expectedOrigin, match.OriginTypeId);
        Assert.DoesNotContain(setup.Pairs, pair => pair.A == b && pair.B == a);
    }
}
