namespace DreamGenClone.Domain.RolePlay.Drama.Random;

/// <summary>
/// B-170 DATA-MODEL section 0: one recorded random draw — stream name, index, the uniform value, and its purpose.
/// Every draw is journaled, so a replay can reproduce the exact value by re-running the counter-based stream.
/// </summary>
public sealed record RngDraw(string StreamName, long Index, decimal Value, string Purpose);
