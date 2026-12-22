namespace TrailKeeper.Services.Core.Contracts;

public enum HikeLogResult
{
    Logged,
    TrailNotFound,
    DateInFuture,
    DateTooOld,
    AlreadyLogged
}