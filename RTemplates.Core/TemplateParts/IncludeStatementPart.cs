using RTemplates.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Resolves and renders a relative child template with either inherited or explicitly mapped context.
    /// </summary>
    internal class IncludeStatementPart : StatementPart
    {
        private static readonly Regex VariableMappingPattern = new Regex(
            @"^([A-Za-z_][A-Za-z0-9_]*)(?:\s+AS\s+([A-Za-z_][A-Za-z0-9_]*))?$",
            RegexOptions.CultureInvariant);

        private readonly Template _template;
        private readonly IReadOnlyList<(string Source, string Target)>? _variableMappings;

        /// <summary>
        /// Loads the referenced template into the active compilation graph.
        /// </summary>
        private IncludeStatementPart(
            string templatePath,
            string? baseDirectory,
            TemplateCompilation compilation,
            IReadOnlyList<(string Source, string Target)>? variableMappings) : base("INCLUDE " + templatePath)
        {
            if (string.IsNullOrEmpty(baseDirectory))
                throw new InvalidOperationException("INCLUDE statements require a file-based template with a base directory.");

            var includedTemplatePath = Path.GetFullPath(Path.Combine(baseDirectory, templatePath));
            _template = new Template(includedTemplatePath, compilation);
            _variableMappings = variableMappings;
        }

        /// <summary>
        /// Parses an INCLUDE path and its optional identifier-to-identifier mappings.
        /// </summary>
        internal static IncludeStatementPart Parse(
            string arguments,
            string? baseDirectory,
            TemplateCompilation compilation,
            int statementPosition,
            out int endPosition)
        {
            var pathEnd = arguments.IndexOf('"', 1);
            if (arguments.Length < 2 || arguments[0] != '"' || pathEnd < 1)
                throw new TemplateParseException("INCLUDE statement requires a quoted template path", statementPosition);

            var templatePath = arguments[1..pathEnd];
            if (string.IsNullOrWhiteSpace(templatePath))
                throw new TemplateParseException("INCLUDE template path cannot be empty", statementPosition);

            var remainingArguments = arguments[(pathEnd + 1)..].Trim();
            IReadOnlyList<(string Source, string Target)>? variableMappings = null;
            if (remainingArguments.Length > 0)
            {
                if (!remainingArguments.StartsWith("WITH ", StringComparison.Ordinal))
                    throw new TemplateParseException("INCLUDE accepts only an optional WITH variable list after the template path", statementPosition);

                variableMappings = ParseVariableMappings(remainingArguments[5..], statementPosition);
            }

            endPosition = statementPosition;
            return new IncludeStatementPart(templatePath, baseDirectory, compilation, variableMappings);
        }

        /// <summary>
        /// Renders the child template with either the complete caller context or a selected projection.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context)
        {
            if (_variableMappings == null)
                return _template.Render(context);

            var includedContext = new Dictionary<string, object?>();
            foreach (var (source, target) in _variableMappings)
            {
                if (context == null || !context.TryGetValue(source, out var value))
                    throw new KeyNotFoundException($"INCLUDE source variable '{source}' was not provided.");

                includedContext.Add(target, value);
            }

            return _template.Render(includedContext);
        }

        /// <summary>
        /// Reports the child template and all of its transitive dependencies.
        /// </summary>
        internal override IEnumerable<string> IncludedFiles
        {
            get
            {
                yield return _template.SourcePath!;
                foreach (var includedFile in _template.IncludedFiles)
                    yield return includedFile;
            }
        }

        /// <summary>
        /// Exposes calls inside the included template for compilation validation.
        /// </summary>
        internal override IEnumerable<CallStatementPart> DefinitionCalls => _template.DefinitionCalls;

        /// <summary>
        /// Parses comma-separated source variables and optional AS target aliases.
        /// </summary>
        private static IReadOnlyList<(string Source, string Target)> ParseVariableMappings(
            string mappings,
            int statementPosition)
        {
            if (string.IsNullOrWhiteSpace(mappings))
                throw new TemplateParseException("INCLUDE WITH requires at least one variable", statementPosition);

            var parsedMappings = new List<(string Source, string Target)>();
            var targetNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mappingText in mappings.Split(','))
            {
                var match = VariableMappingPattern.Match(mappingText.Trim());
                if (!match.Success)
                    throw new TemplateParseException("INCLUDE variable mappings must have the form 'variable [AS newName]'", statementPosition);

                var source = match.Groups[1].Value;
                var target = match.Groups[2].Success ? match.Groups[2].Value : source;
                if (!targetNames.Add(target))
                    throw new TemplateParseException($"INCLUDE target variable '{target}' is specified more than once", statementPosition);

                parsedMappings.Add((source, target));
            }

            return parsedMappings;
        }
    }
}
