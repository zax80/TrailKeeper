using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace TrailKeeper.Web.Infrastructure;

public static class EnumDisplayExtensions
{
    public static string GetDisplayName(this Enum value)
    {
        return value.GetType()
            .GetMember(value.ToString())
            .FirstOrDefault()?
            .GetCustomAttribute<DisplayAttribute>()?
            .GetName()
            ?? value.ToString();
    }
}