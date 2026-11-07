using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DreamGenClone.Infrastructure.Configuration;

/// <summary>
/// B-171: registers <see cref="RolePlayMemoryOptions"/> from configuration and fails fast at startup when the
/// encounter-confidence thresholds are missing or out of range. Shared by <c>Program.cs</c> and the options
/// validation test so both exercise the exact same registration.
/// </summary>
public static class RolePlayMemoryOptionsRegistration
{
    public static void Add(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RolePlayMemoryOptions>()
            .Bind(configuration.GetSection(RolePlayMemoryOptions.SectionName))
            .Validate(o => o.EncounterStartConfidenceThreshold is > 0m and <= 1m,
                "RolePlayMemory:EncounterStartConfidenceThreshold must be configured with a value in (0, 1].")
            .Validate(o => o.EncounterEndConfidenceThreshold is > 0m and <= 1m,
                "RolePlayMemory:EncounterEndConfidenceThreshold must be configured with a value in (0, 1].")
            .ValidateOnStart();
    }
}
