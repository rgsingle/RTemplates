using RTemplates.Core.Lexing;
using RTemplates.Core.Parsing;
using RTemplates.Core.Syntax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RTemplates.Core.Compilation
{
    /// <summary>
    /// Builds and validates the dependency and reusable-definition graph for one rendering entry point.
    /// </summary>
    internal sealed class TemplateCompilation
    {
        private static readonly StringComparer PathComparison =
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        private readonly Dictionary<string, DefinitionNode> _definitions = new(StringComparer.Ordinal);
        private readonly HashSet<string> _activeSources = new(PathComparison);
        private readonly HashSet<string> _importedDefinitions = new(PathComparison);
        private readonly HashSet<string> _dependencies = new(PathComparison);

        /// <summary>
        /// Gets all include and definition-import files required by the graph.
        /// </summary>
        internal IReadOnlyCollection<string> Dependencies => _dependencies;

        /// <summary>
        /// Lexes and parses a file while participating in active-source cycle detection.
        /// </summary>
        internal TemplateDocument CompileFile(string path)
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Template file '{path}' was not found.", fullPath);

            BeginSource(fullPath);
            try
            {
                var source = File.ReadAllText(fullPath);
                var tokens = new TemplateLexer(source, fullPath).Lex();
                return new TemplateParser(tokens, this).Parse();
            }
            finally
            {
                EndSource(fullPath);
            }
        }

        /// <summary>
        /// Compiles an included document and records it as a graph dependency.
        /// </summary>
        internal TemplateDocument CompileIncludeFile(string path)
        {
            var fullPath = Path.GetFullPath(path);
            _dependencies.Add(fullPath);
            return CompileFile(fullPath);
        }

        /// <summary>
        /// Loads and deduplicates a definition-only source file into the graph.
        /// </summary>
        internal void ImportDefinitionFile(string path, int position)
        {
            var fullPath = Path.GetFullPath(path);
            _dependencies.Add(fullPath);
            if (_importedDefinitions.Contains(fullPath))
                return;

            if (_activeSources.Contains(fullPath))
                throw new TemplateParseException($"Circular definition import '{fullPath}'", position);

            var library = CompileFile(fullPath);
            if (!library.IsDefinitionLibrary)
            {
                throw new TemplateParseException(
                    $"Definition import '{path}' may contain only definitions, imports, comments, and whitespace",
                    position);
            }

            _importedDefinitions.Add(fullPath);
        }

        /// <summary>
        /// Registers one parsed definition and rejects duplicate graph names.
        /// </summary>
        internal void RegisterDefinition(DefinitionNode definition)
        {
            if (!_definitions.TryAdd(definition.Name, definition))
            {
                throw new TemplateParseException(
                    $"Definition '{definition.Name}' is specified more than once",
                    definition.Location.Offset);
            }
        }

        /// <summary>
        /// Validates calls, argument interfaces, and cycles across every graph definition.
        /// </summary>
        internal void Validate(TemplateDocument entryDocument)
        {
            var calls = entryDocument.Calls.ToList();
            foreach (var definition in _definitions.Values)
                calls.AddRange(definition.Calls);

            foreach (var call in calls)
            {
                if (!_definitions.TryGetValue(call.DefinitionName, out var definition))
                {
                    throw new TemplateParseException(
                        $"Definition '{call.DefinitionName}' was not found",
                        call.Location.Offset);
                }

                ValidateArguments(call, definition);
            }

            var callGraph = _definitions.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.Calls
                    .Select(call => call.DefinitionName)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray(),
                StringComparer.Ordinal);
            DetectRecursiveDefinitions(callGraph);
        }

        /// <summary>
        /// Resolves a compiled definition or reports the call-site failure.
        /// </summary>
        internal DefinitionNode GetDefinition(string name, int position)
        {
            if (_definitions.TryGetValue(name, out var definition))
                return definition;

            throw new KeyNotFoundException($"Definition '{name}' was not found at position {position}.");
        }

        /// <summary>
        /// Marks a source active so direct or transitive source cycles fail before recursion continues.
        /// </summary>
        private void BeginSource(string path)
        {
            if (!_activeSources.Add(path))
                throw new InvalidOperationException($"A circular template reference was detected at '{path}'.");
        }

        /// <summary>
        /// Removes a source from active cycle tracking after parsing completes.
        /// </summary>
        private void EndSource(string path) => _activeSources.Remove(path);

        /// <summary>
        /// Validates all CALL mappings against a target definition's parameter interface.
        /// </summary>
        private static void ValidateArguments(CallNode call, DefinitionNode definition)
        {
            var parameters = definition.Parameters
                .Select(parameter => parameter.Name)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var argument in call.Arguments)
            {
                if (!parameters.Contains(argument.Target))
                {
                    throw new TemplateParseException(
                        $"CALL '{call.DefinitionName}' does not define parameter '{argument.Target}'",
                        call.Location.Offset);
                }
            }

            var supplied = call.Arguments
                .Select(argument => argument.Target)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var parameter in definition.Parameters)
            {
                if (parameter.DefaultExpression == null && !supplied.Contains(parameter.Name))
                {
                    throw new TemplateParseException(
                        $"CALL '{definition.Name}' is missing required parameter '{parameter.Name}'",
                        call.Location.Offset);
                }
            }
        }

        /// <summary>
        /// Detects recursive definition call graphs after all definitions have been compiled.
        /// </summary>
        private static void DetectRecursiveDefinitions(IReadOnlyDictionary<string, string[]> callGraph)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var visiting = new HashSet<string>(StringComparer.Ordinal);
            var path = new Stack<string>();
            foreach (var definition in callGraph.Keys)
                VisitDefinition(definition, callGraph, visited, visiting, path);
        }

        /// <summary>
        /// Traverses one definition and reports the concrete recursive path when revisited.
        /// </summary>
        private static void VisitDefinition(
            string definition,
            IReadOnlyDictionary<string, string[]> callGraph,
            HashSet<string> visited,
            HashSet<string> visiting,
            Stack<string> path)
        {
            if (visited.Contains(definition))
                return;
            if (!visiting.Add(definition))
            {
                var cycle = path.Reverse().TakeWhile(name => !string.Equals(name, definition, StringComparison.Ordinal))
                    .Prepend(definition)
                    .Reverse()
                    .Append(definition);
                throw new InvalidOperationException(
                    $"Recursive definition call detected: {string.Join(" -> ", cycle)}.");
            }

            path.Push(definition);
            foreach (var called in callGraph[definition])
            {
                if (callGraph.ContainsKey(called))
                    VisitDefinition(called, callGraph, visited, visiting, path);
            }
            path.Pop();
            visiting.Remove(definition);
            visited.Add(definition);
        }
    }
}
