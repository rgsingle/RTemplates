using RTemplates.Core.Compilation;
using RTemplates.Core.Rendering;
using RTemplates.Core.Syntax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RTemplates.Core
{
    /// <summary>
    /// Provides the file-based compatibility facade for compiling and rendering templates.
    /// </summary>
    public class Template
    {
        private readonly TemplateDocument _document;
        private readonly TemplateCompilation _compilation;
        private readonly IReadOnlyCollection<string> _includedFiles;

        /// <summary>
        /// Gets the directory used to resolve relative includes and definition imports.
        /// </summary>
        public string? BaseDirectory { get; }

        /// <summary>
        /// Gets the absolute source path for the file-backed entry template.
        /// </summary>
        internal string? SourcePath { get; }

        /// <summary>
        /// Gets all include and definition files required by the compiled graph.
        /// </summary>
        public IReadOnlyCollection<string> IncludedFiles => _includedFiles;

        /// <summary>
        /// Loads and validates a template without external definition imports.
        /// </summary>
        public Template(string templatePath)
            : this(templatePath, Array.Empty<string>())
        {
        }

        /// <summary>
        /// Loads and validates a template with manifest-supplied definition libraries.
        /// </summary>
        public Template(string templatePath, IEnumerable<string>? definitionImports)
        {
            ArgumentNullException.ThrowIfNull(templatePath);

            var fullPath = Path.GetFullPath(templatePath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Template file '{templatePath}' was not found.", fullPath);

            BaseDirectory = Path.GetDirectoryName(fullPath);
            SourcePath = fullPath;
            _compilation = new TemplateCompilation();
            foreach (var importPath in definitionImports ?? Array.Empty<string>())
                _compilation.ImportDefinitionFile(importPath, 0);

            _document = _compilation.CompileFile(fullPath);
            _compilation.Validate(_document);
            _includedFiles = _compilation.Dependencies
                .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>
        /// Renders the compiled entry point with a fresh scoped render context.
        /// </summary>
        public string Render(IReadOnlyDictionary<string, object?>? context)
        {
            return new TemplateRenderer(_compilation).Render(_document, context);
        }
    }
}
