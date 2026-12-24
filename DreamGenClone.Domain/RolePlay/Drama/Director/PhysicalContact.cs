using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-508: the single classification for a storylet that performs physical encounter contact. It reads the ladder
/// tag and every authored effect (including check outcomes), so a non-ladder beat such as <c>om.touch</c> cannot
/// bypass the opening gate by writing <c>intimacy-step</c> from an outcome branch. Finish beats are handled by the
/// encounter machinery, not by this pre-contact gate.
/// </summary>
public static class PhysicalContact
{
    public static bool IsContact(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        if (storylet.Tags.Contains("ladder", StringComparer.Ordinal))
        {
            return true;
        }

        foreach (var effect in storylet.Effects)
        {
            if (WritesIntimacyStep(effect))
            {
                return true;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (WritesIntimacyStep(effect))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    internal static bool WritesIntimacyStep(string? effect)
        => !string.IsNullOrWhiteSpace(effect)
            && (effect.Contains("fact('intimacy-step'", StringComparison.Ordinal)
                || effect.Contains("fact(\"intimacy-step\"", StringComparison.Ordinal));
}