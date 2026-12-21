using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Tests.RolePlay.Drama.Catalog;

public sealed class ContentPackFormatTests
{
    [Fact]
    public void WriteEntry_ReadEntry_RoundTripsByteIdentical()
    {
        var entry = new ContentPackEntry(
            "Storylet",
            "ladder.1c.first-kiss",
            "Global",
            "First kiss",
            "The first kiss beat.",
            "- legacy: ClimaxBeatEntries#42 (stage 1, sub-beat c)\n- generated: prompt v1 (DeepSeek flash, call 7)",
            "{\"preconditions\":\"true\"}");

        var text = ContentPackFormat.WriteEntry(entry);
        var reparsed = ContentPackFormat.ReadEntry(text);

        Assert.Equal(entry, reparsed);
        Assert.Equal(text, ContentPackFormat.WriteEntry(reparsed));
    }

    [Fact]
    public void ReadEntry_WriteEntry_ReproducesCanonicalInput()
    {
        var text = "---\nkind: Storylet\nentryId: ladder.1c.first-kiss\nscope: Global\ntitle: First kiss\n---\n\n## Description\nFirst kiss.\n\n## Source\n- legacy: ClimaxBeatEntries#42 (stage 1)\n\n## Payload\n```json\n{\"preconditions\":\"true\"}\n```\n";

        var entry = ContentPackFormat.ReadEntry(text);

        Assert.Equal(text, ContentPackFormat.WriteEntry(entry));
    }

    [Fact]
    public void ReadEntry_MissingFrontMatterDelimiter_Throws()
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => ContentPackFormat.ReadEntry("## Description\nx\n"));
        Assert.Equal("DRAMA-SEED-001", ex.Code);
    }

    [Fact]
    public void ReadEntry_MissingRequiredFrontMatterKey_Throws()
    {
        var text = "---\nkind: Storylet\nscope: Global\ntitle: T\n---\n\n## Description\nx\n\n## Source\n- legacy: r\n\n## Payload\n```json\n{}\n```\n";

        var ex = Assert.Throws<DramaConfigurationException>(() => ContentPackFormat.ReadEntry(text));
        Assert.Equal("DRAMA-SEED-001", ex.Code);
        Assert.Contains("entryId", ex.Message);
    }

    [Fact]
    public void ReadEntry_UnknownFrontMatterKey_Throws()
    {
        var text = "---\nkind: Storylet\nentryId: e\nscope: Global\ntitle: T\nbogus: x\n---\n\n## Description\nx\n\n## Source\n- legacy: r\n\n## Payload\n```json\n{}\n```\n";

        var ex = Assert.Throws<DramaConfigurationException>(() => ContentPackFormat.ReadEntry(text));
        Assert.Equal("DRAMA-SEED-001", ex.Code);
    }

    [Fact]
    public void ReadEntry_MissingJsonBlock_Throws()
    {
        var text = "---\nkind: Storylet\nentryId: e\nscope: Global\ntitle: T\n---\n\n## Description\nx\n\n## Source\n- legacy: r\n\n## Payload\nno fence here\n";

        var ex = Assert.Throws<DramaConfigurationException>(() => ContentPackFormat.ReadEntry(text));
        Assert.Equal("DRAMA-SEED-001", ex.Code);
    }

    [Fact]
    public void ReadEntry_TwoJsonBlocks_Throws()
    {
        var text = "---\nkind: Storylet\nentryId: e\nscope: Global\ntitle: T\n---\n\n## Description\nx\n\n## Source\n- legacy: r\n\n## Payload\n```json\n{}\n```\n```json\n{}\n```\n";

        var ex = Assert.Throws<DramaConfigurationException>(() => ContentPackFormat.ReadEntry(text));
        Assert.Equal("DRAMA-SEED-001", ex.Code);
    }

    [Fact]
    public void WriteManifest_ReadManifest_RoundTripsByteIdentical()
    {
        var manifest = new ContentPackManifest("drama-core", "1.0", "2026-11-03T00:00:00.0000000Z", 2, "abc");

        var json = ContentPackFormat.WriteManifest(manifest);
        var reparsed = ContentPackFormat.ReadManifest(json);

        Assert.Equal(manifest, reparsed);
        Assert.Equal(json, ContentPackFormat.WriteManifest(reparsed));
    }

    [Fact]
    public void Sha256Hex_KnownVector()
    {
        Assert.Equal(
            "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            ContentPackFormat.Sha256Hex(""));
    }

    [Fact]
    public void ComputePackHash_IsOrderIndependentAndLowercaseHex()
    {
        var hashes = new[] { "abc", "def", "123" };

        var forward = ContentPackFormat.ComputePackHash(hashes);
        var reversed = ContentPackFormat.ComputePackHash(hashes.Reverse());

        Assert.Equal(forward, reversed);
        Assert.Equal(64, forward.Length);
        Assert.Equal(forward, forward.ToLowerInvariant());
    }
}
