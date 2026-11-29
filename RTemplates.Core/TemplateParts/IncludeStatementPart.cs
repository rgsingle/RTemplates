using RTemplates.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace RTemplates.Core.TemplateParts
{
    internal class IncludeStatementPart : StatementPart
    {
        private static readonly Regex VariableMappingPattern = new Regex(
            @"^([A-Za-z_][A-Za-z0-9_]*)(?:\s+AS\s+([A-Za-z_][A-Za-z0-9_]*))?$",
            RegexOptions.CultureInvariant);

        private readonly Template _template;
        private readonly IReadOnlyList<(string Source, string Target)>? _variableMappings;

        private IncludeStatementPart(
            string templatePath,
            string? baseDirectory,
            IReadOnlyList<(string Source, string Target)>? variableMappings) : base("INCLUDE " + templatePath)
        {
            if (string.IsNullOrEmpty(baseDirectory))
                throw new InvalidOperationException("INCLUDE statements require a file-based template with a base directory.");

            var includedTemplatePath = Path.GetFullPath(Path.Combine(baseDirectory, templatePath));
            _template = new Template(includedTemplatePath);
            _variableMappings = variableMappings;
        }

        internal static IncludeStatementPart Parse(
            string arguments,
            string? baseDirectory,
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
            return new IncludeStatementPart(templatePath, baseDirectory, variableMappings);
        }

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

        internal override IEnumerable<string> IncludedFiles
        {
            get
            {
                yield return _template.SourcePath!;
                foreach (var includedFile in _template.IncludedFiles)
                    yield return includedFile;
            }
        }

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
