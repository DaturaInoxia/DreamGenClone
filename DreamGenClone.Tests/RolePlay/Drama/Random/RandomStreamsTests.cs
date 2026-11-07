using DreamGenClone.Domain.RolePlay.Drama.Random;

namespace DreamGenClone.Tests.RolePlay.Drama.Random;

public sealed class RandomStreamsTests
{
    [Fact]
    public void Fnv1a64_EmptyString_IsOffsetBasis()
    {
        Assert.Equal(0xCBF29CE484222325UL, RandomStreams.Fnv1a64(string.Empty));
    }

    [Fact]
    public void SplitMix64_IsDeterministic()
    {
        Assert.Equal(RandomStreams.SplitMix64(0UL), RandomStreams.SplitMix64(0UL));
        Assert.Equal(RandomStreams.SplitMix64(123UL), RandomStreams.SplitMix64(123UL));
    }

    [Fact]
    public void SplitMix64_DiffersAcrossInputs()
    {
        Assert.NotEqual(RandomStreams.SplitMix64(0UL), RandomStreams.SplitMix64(1UL));
    }

    [Fact]
    public void Draw_SameSeedStreamIndex_SameValue()
    {
        var streamSeed = RandomStreams.StreamSeed(42UL, "genesis");
        Assert.Equal(RandomStreams.Draw(streamSeed, 0), RandomStreams.Draw(streamSeed, 0));
        Assert.Equal(RandomStreams.Draw(streamSeed, 5), RandomStreams.Draw(streamSeed, 5));
    }

    [Fact]
    public void Draw_DifferentIndex_DifferentValue()
    {
        var streamSeed = RandomStreams.StreamSeed(42UL, "genesis");
        Assert.NotEqual(RandomStreams.Draw(streamSeed, 0), RandomStreams.Draw(streamSeed, 1));
    }

    [Fact]
    public void Streams_AreIndependent()
    {
        Assert.NotEqual(
            RandomStreams.StreamSeed(42UL, "alpha"),
            RandomStreams.StreamSeed(42UL, "beta"));
        Assert.NotEqual(
            RandomStreams.StreamSeed(42UL, "alpha"),
            RandomStreams.StreamSeed(43UL, "alpha"));
    }

    [Fact]
    public void Uniform_IsInUnitInterval()
    {
        var streamSeed = RandomStreams.StreamSeed(7UL, "draws");
        for (long i = 0; i < 1000; i++)
        {
            var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, i));
            Assert.InRange(value, 0m, 1m);
            Assert.True(value < 1m);
        }
    }
}
