using RTemplates.Core.TemplateParts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RTemplates.Core
{
    /// <summary>
    /// Coordinates definitions, dependencies, and graph validation while one template tree is compiled.
    /// </summary>
    internal sealed class TemplateCompilation
    {
        private static readonly StringComparer PathComparison =
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        private readonly Dictionary<string, DefinitionStatementPart> _definitions = new(StringComparer.Ordinal);
        private readonly HashSet<string> _activeSources = new(PathComparison);
        private readonly HashSet<string> _importedDefinitions = new(PathComparison);
        private readonly HashSet<string> _dependencies = new(PathComparison);

        /// <summary>
        /// Gets the definition and include source paths needed by the compiled entry point.
        /// </summary>
        internal IReadOnlyCollection<string> Dependencies => _dependencies;

        /// <summary>
        /// Marks a source as active so circular include and import graphs are detected while parsing.
        /// </summary>
        internal void BeginSource(string path)
        {
            if (!_activeSources.Add(path))
                throw new InvalidOperationException($"A circular template reference was detected at '{path}'.");
        }

        /// <summary>
        /// Removes a source from the active parse graph after its parse attempt finishes.
        /// </summary>
        internal void EndSource(string path) => _activeSources.Remove(path);

        /// <summary>
        /// Adds a named definition and rejects duplicate names within the current compilation graph.
        /// </summary>
        internal void RegisterDefinition(DefinitionStatementPart definition)
        {
            if (!_definitions.TryAdd(definition.Name, definition))
                throw new TemplateParseException(
                    $"Definition '{definition.Name}' is specified more than once",
                    definition.Position);
        }

        /// <summary>
        /// Loads and deduplicates a definition-only library relative to its importing source.
        /// </summary>
        internal void ImportDefinitionFile(string path, int position)
        {
            var fullPath = Path.GetFullPath(path);
            _dependencies.Add(fullPath);
            if (_importedDefinitions.Contains(fullPath))
                return;

            if (_activeSources.Contains(fullPath))
                throw new TemplateParseException($"Circular definition import '{fullPath}'", position);

            var library = new Template(fullPath, this);
            if (!library.IsDefinitionLibrary)
                throw new TemplateParseException($"Definition import '{path}' may contain only definitions, imports, comments, and whitespace", position);

            _importedDefinitions.Add(fullPath);
        }

        /// <summary>
        /// Validates every call and rejects recursive definition graphs after all sources are registered.
        /// </summary>
        internal void Validate(IReadOnlyList<TemplatePartBase> entryParts)
        {
            var calls = entryParts.SelectMany(part => part.DefinitionCalls).ToList();
            foreach (var definition in _definitions.Values)
                calls.AddRange(definition.DefinitionCalls);

            foreach (var call in calls)
            {
                if (!_definitions.TryGetValue(call.DefinitionName, out var definition))
                    throw new TemplateParseException($"Definition '{call.DefinitionName}' was not found", call.Position);

                call.ValidateArguments(definition);
            }

            var callGraph = _definitions.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.DefinitionCalls.Select(call => call.DefinitionName).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);
            DetectRecursiveDefinitions(callGraph);
        }

        /// <summary>
        /// Resolves a previously compiled definition or reports the call site that requested it.
        /// </summary>
        internal DefinitionStatementPart GetDefinition(string name, int position)
        {
            if (_definitions.TryGetValue(name, out var definition))
                return definition;

            throw new KeyNotFoundException($"Definition '{name}' was not found at position {position}.");
        }

        /// <summary>
        /// Traverses the definition call graph and fails before rendering if any cycle exists.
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
        /// Traverses one definition and its dependencies while maintaining cycle-detection state.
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
            foreach (var calledDefinition in callGraph[definition])
            {
                if (callGraph.ContainsKey(calledDefinition))
                    VisitDefinition(calledDefinition, callGraph, visited, visiting, path);
            }
            path.Pop();
            visiting.Remove(definition);
            visited.Add(definition);
        }
    }
}
