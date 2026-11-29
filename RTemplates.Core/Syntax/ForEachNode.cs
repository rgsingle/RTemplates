using RTemplates.Core.Lexing;
using System.Collections.Generic;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents array iteration with item and index scopes.
    /// </summary>
    internal sealed class ForEachNode : TemplateNode
    {
        /// <summary>
        /// Initializes a FOREACH statement and its parsed body.
        /// </summary>
        internal ForEachNode(
            string variable,
            SourceExpression collection,
            bool collectionIsVariable,
            string indexVariable,
            TemplateDocument body,
            SourceLocation location) : base(location)
        {
            Variable = variable;
            Collection = collection;
            CollectionIsVariable = collectionIsVariable;
            IndexVariable = indexVariable;
            Body = body;
        }

        /// <summary>
        /// Gets the element variable name.
        /// </summary>
        internal string Variable { get; }

        /// <summary>
        /// Gets the source collection expression.
        /// </summary>
        internal SourceExpression Collection { get; }

        /// <summary>
        /// Gets whether the source is a bare variable name.
        /// </summary>
        internal bool CollectionIsVariable { get; }

        /// <summary>
        /// Gets the iteration index variable name.
        /// </summary>
        internal string IndexVariable { get; }

        /// <summary>
        /// Gets the repeated body.
        /// </summary>
        internal TemplateDocument Body { get; }

        /// <summary>
        /// Enumerates calls nested in the iteration body.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Body.Calls;
    }
}
