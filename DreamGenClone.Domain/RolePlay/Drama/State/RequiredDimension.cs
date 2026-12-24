namespace DreamGenClone.Domain.RolePlay.Drama.State;

public static class RequiredDimension
{
    public static decimal Read(IReadOnlyDictionary<string, decimal> dimensions, string dimension, string owner)
        => dimensions.TryGetValue(dimension, out var value)
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002", $"{owner} has no required dimension '{dimension}'.");
}
