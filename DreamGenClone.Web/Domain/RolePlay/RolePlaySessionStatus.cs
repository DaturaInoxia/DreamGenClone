namespace DreamGenClone.Web.Domain.RolePlay;

public enum RolePlaySessionStatus
{
    NotStarted = 0,
    InProgress = 1,

    /// <summary>B-170 DATA-MODEL 2.9 (A-17): set only by the Drama Engine when its closing step completes.</summary>
    Completed = 2,
}
