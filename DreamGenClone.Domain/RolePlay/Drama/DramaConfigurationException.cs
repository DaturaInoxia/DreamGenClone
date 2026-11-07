namespace DreamGenClone.Domain.RolePlay.Drama;

/// <summary>
/// B-170 DATA-MODEL section 0: the Drama fail-fast exception. It always carries a diagnostic code from DATA-MODEL
/// section 12 and identifies the failing entry/field. There are no fallbacks and no silent recovery (I-01).
/// </summary>
public sealed class DramaConfigurationException : Exception
{
    public string Code { get; }

    public DramaConfigurationException(string code, string message)
        : base($"{code}: {message}")
    {
        Code = code;
    }
}
