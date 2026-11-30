using RTemplates.Core;

namespace RTemplates.Tests.Core;

internal static class CoreTemplateFixture
{
    internal static Template Load(string category, string fileName)
    {
        return new Template(GetTemplatePath(category, fileName));
    }

    /// <summary>
    /// Resolves one checked-in Core template fixture path.
    /// </summary>
    internal static string GetTemplatePath(string category, string fileName)
    {
        return Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            "Core",
            category,
            fileName);
    }
}
