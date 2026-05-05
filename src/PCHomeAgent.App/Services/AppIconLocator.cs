using System.IO;

namespace PCHomeAgent.App.Services;

internal static class AppIconLocator
{
    private const string IconRelativePath = "Assets\\pchomeagent.ico";

    public static string GetIconPath()
    {
        return Path.Combine(AppContext.BaseDirectory, IconRelativePath);
    }
}
