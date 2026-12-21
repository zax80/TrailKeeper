namespace TrailKeeper.Services.Core.Contracts;

public enum UserActionResult
{
    Done,
    UserNotFound,
    CannotChangeOwnAccount,
    LastAdministrator,
    AdministratorCannotBeLocked
}