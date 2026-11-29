using System;
using System.Collections.Generic;
using System.IO;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Loads named definitions from a file without emitting that library's contents.
    /// </summary>
    internal sealed class ImportStatementPart : StatementPart
    {
        private readonly string _sourcePath;

        /// <summary>
        /// Resolves and registers a definition library during compilation.
        /// </summary>
        private ImportStatementPart(string templatePath, string? baseDirectory, TemplateCompilation compilation, int position)
            : base("IMPORT " + templatePath)
        {
            if (string.IsNullOrEmpty(baseDirectory))
                throw new InvalidOperationException("IMPORT statements require a file-based template with a base directory.");

            _sourcePath = Path.GetFullPath(Path.Combine(baseDirectory, templatePath));
            compilation.ImportDefinitionFile(_sourcePath, position);
        }

        /// <summary>
        /// Parses an IMPORT statement and records the referenced definition library.
        /// </summary>
        internal static ImportStatementPart Parse(
            string arguments,
            string? baseDirectory,
            TemplateCompilation compilation,
            int statementPosition,
            out int endPosition)
        {
            var path = ParseQuotedPath(arguments, "IMPORT", statementPosition);
            endPosition = statementPosition;
            return new ImportStatementPart(path, baseDirectory, compilation, statementPosition);
        }

        /// <summary>
        /// Emits no content because imports affect compilation rather than document output.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context) => string.Empty;

        /// <summary>
        /// Exposes the imported library as a source dependency.
        /// </summary>
        internal override IEnumerable<string> IncludedFiles
        {
            get
            {
                yield return _sourcePath;
            }
        }
    }
}
