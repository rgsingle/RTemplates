using System;
using System.Collections.Generic;

namespace RTemplates.Core.Rendering
{
    /// <summary>
    /// Holds one immutable view of render variables and creates isolated child scopes.
    /// </summary>
    internal sealed class RenderContext
    {
        private static readonly IReadOnlyDictionary<string, object?> EmptyValues =
            new Dictionary<string, object?>(StringComparer.Ordinal);

        /// <summary>
        /// Initializes a render scope over the caller-provided values without mutating them.
        /// </summary>
        internal RenderContext(IReadOnlyDictionary<string, object?>? values)
        {
            Values = values ?? EmptyValues;
        }

        /// <summary>
        /// Gets the variables visible in this scope.
        /// </summary>
        internal IReadOnlyDictionary<string, object?> Values { get; }

        /// <summary>
        /// Creates a child scope containing the current variables plus replacement loop values.
        /// </summary>
        internal RenderContext WithValues(IReadOnlyDictionary<string, object?> values)
        {
            var child = new Dictionary<string, object?>(Values);
            foreach (var value in values)
                child[value.Key] = value.Value;
            return new RenderContext(child);
        }

        /// <summary>
        /// Attempts to resolve one variable in the current scope.
        /// </summary>
        internal bool TryGetValue(string name, out object? value) =>
            Values.TryGetValue(name, out value);
    }
}
