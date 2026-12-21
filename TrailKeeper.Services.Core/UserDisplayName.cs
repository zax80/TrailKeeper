namespace TrailKeeper.Services.Core;

internal static class UserDisplayName
{
    // Public pages never show the full e-mail address used as user name.
    public static string From(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return "Anonymous";
        }

        int atIndex = userName.IndexOf('@');

        return atIndex > 0 ? userName[..atIndex] : userName;
    }
}