using RTemplates.Core;

namespace RTemplates.Tests.Core;

internal static class CoreTemplateFixture
{
    internal static Template Load(string category, string fileName)
    {
        var templatePath = Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            "Core",
            category,
            fileName);

        return new Template(templatePath);
    }
}
