using System;
using System.Collections.Generic;
using System.Linq;

namespace RTemplates.Core
{
    /// <summary>
    /// Represents one fully parsed template source and owns its typed syntax tree.
    /// </summary>
    internal sealed class TemplateDocument
    {
        /// <summary>
        /// Initializes a parsed document with its top-level syntax nodes.
        /// </summary>
        internal TemplateDocument(IReadOnlyList<TemplateNode> nodes)
        {
            Nodes = nodes;
        }

        /// <summary>
        /// Gets the document's top-level syntax nodes in source order.
        /// </summary>
        internal IReadOnlyList<TemplateNode> Nodes { get; }

        /// <summary>
        /// Indicates whether the document contains only reusable definition-library syntax.
        /// </summary>
        internal bool IsDefinitionLibrary =>
            Nodes.All(node => node is DefinitionNode or ImportNode or CommentNode ||
                node is TextNode text && text.IsWhitespace);

        /// <summary>
        /// Enumerates every definition call reachable from this document.
        /// </summary>
        internal IEnumerable<CallNode> Calls =>
            Nodes.SelectMany(node => node.Calls);
    }

    /// <summary>
    /// Defines the source-aware data contract shared by all typed template syntax nodes.
    /// </summary>
    internal abstract class TemplateNode
    {
        /// <summary>
        /// Initializes a syntax node with its originating source location.
        /// </summary>
        protected TemplateNode(SourceLocation location)
        {
            Location = location;
        }

        /// <summary>
        /// Gets the node's source position and identity.
        /// </summary>
        internal SourceLocation Location { get; }

        /// <summary>
        /// Enumerates definition calls contained by this node and its descendants.
        /// </summary>
        internal virtual IEnumerable<CallNode> Calls => Array.Empty<CallNode>();
    }

    /// <summary>
    /// Preserves a literal source segment for rendering without transformation.
    /// </summary>
    internal sealed class TextNode : TemplateNode
    {
        /// <summary>
        /// Initializes a literal text node.
        /// </summary>
        internal TextNode(string text, SourceLocation location) : base(location)
        {
            Text = text;
        }

        /// <summary>
        /// Gets the exact source text represented by this node.
        /// </summary>
        internal string Text { get; }

        /// <summary>
        /// Indicates whether this node contains only whitespace.
        /// </summary>
        internal bool IsWhitespace => string.IsNullOrWhiteSpace(Text);
    }

    /// <summary>
    /// Represents a comment that is parsed but omitted during rendering.
    /// </summary>
    internal sealed class CommentNode : TemplateNode
    {
        /// <summary>
        /// Initializes a comment node at its source location.
        /// </summary>
        internal CommentNode(SourceLocation location) : base(location)
        {
        }
    }

    /// <summary>
    /// Represents an expression whose result is inserted into rendered output.
    /// </summary>
    internal sealed class ExpressionNode : TemplateNode
    {
        /// <summary>
        /// Initializes an expression node with its original expression text.
        /// </summary>
        internal ExpressionNode(string expression, SourceLocation location) : base(location)
        {
            Expression = expression;
        }

        /// <summary>
        /// Gets the expression text passed to the expression evaluator.
        /// </summary>
        internal string Expression { get; }
    }

    /// <summary>
    /// Stores one conditional branch and its parsed body.
    /// </summary>
    internal sealed class ConditionalBranch
    {
        /// <summary>
        /// Initializes one branch of an IF statement.
        /// </summary>
        internal ConditionalBranch(string condition, TemplateDocument body)
        {
            Condition = condition;
            Body = body;
        }

        /// <summary>
        /// Gets the expression required to select this branch.
        /// </summary>
        internal string Condition { get; }

        /// <summary>
        /// Gets the branch's parsed body.
        /// </summary>
        internal TemplateDocument Body { get; }
    }

    /// <summary>
    /// Represents a conditional statement and its ordered branches.
    /// </summary>
    internal sealed class IfNode : TemplateNode
    {
        /// <summary>
        /// Initializes an IF statement with optional alternate and fallback branches.
        /// </summary>
        internal IfNode(
            ConditionalBranch firstBranch,
            IReadOnlyList<ConditionalBranch> elseIfBranches,
            TemplateDocument? elseBody,
            SourceLocation location) : base(location)
        {
            FirstBranch = firstBranch;
            ElseIfBranches = elseIfBranches;
            ElseBody = elseBody;
        }

        /// <summary>
        /// Gets the primary condition and body.
        /// </summary>
        internal ConditionalBranch FirstBranch { get; }

        /// <summary>
        /// Gets alternate branches in declaration order.
        /// </summary>
        internal IReadOnlyList<ConditionalBranch> ElseIfBranches { get; }

        /// <summary>
        /// Gets the optional final branch.
        /// </summary>
        internal TemplateDocument? ElseBody { get; }

        /// <summary>
        /// Enumerates calls from every reachable conditional branch.
        /// </summary>
        internal override IEnumerable<CallNode> Calls =>
            FirstBranch.Body.Calls
                .Concat(ElseIfBranches.SelectMany(branch => branch.Body.Calls))
                .Concat(ElseBody?.Calls ?? Array.Empty<CallNode>());
    }

    /// <summary>
    /// Represents an integer-indexed repetition statement.
    /// </summary>
    internal sealed class ForNode : TemplateNode
    {
        /// <summary>
        /// Initializes a FOR statement with its iteration variable, bound, and parsed body.
        /// </summary>
        internal ForNode(
            string variable,
            string upperBound,
            TemplateDocument body,
            SourceLocation location) : base(location)
        {
            Variable = variable;
            UpperBound = upperBound;
            Body = body;
        }

        /// <summary>
        /// Gets the zero-based iteration variable name.
        /// </summary>
        internal string Variable { get; }

        /// <summary>
        /// Gets the integer upper-bound expression.
        /// </summary>
        internal string UpperBound { get; }

        /// <summary>
        /// Gets the repeated body.
        /// </summary>
        internal TemplateDocument Body { get; }

        /// <summary>
        /// Enumerates calls nested in the repeated body.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Body.Calls;
    }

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
            string collection,
            string indexVariable,
            TemplateDocument body,
            SourceLocation location) : base(location)
        {
            Variable = variable;
            Collection = collection;
            IndexVariable = indexVariable;
            Body = body;
        }

        /// <summary>
        /// Gets the element variable name.
        /// </summary>
        internal string Variable { get; }

        /// <summary>
        /// Gets the source collection variable name.
        /// </summary>
        internal string Collection { get; }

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

    /// <summary>
    /// Stores one include-time source-to-target variable mapping.
    /// </summary>
    internal sealed record VariableMapping(string Source, string Target);

    /// <summary>
    /// Represents a parsed relative include and its child document.
    /// </summary>
    internal sealed class IncludeNode : TemplateNode
    {
        /// <summary>
        /// Initializes an include with its resolved path, child document, and optional mappings.
        /// </summary>
        internal IncludeNode(
            string sourcePath,
            TemplateDocument document,
            IReadOnlyList<VariableMapping>? mappings,
            SourceLocation location) : base(location)
        {
            SourcePath = sourcePath;
            Document = document;
            Mappings = mappings;
        }

        /// <summary>
        /// Gets the absolute included source path.
        /// </summary>
        internal string SourcePath { get; }

        /// <summary>
        /// Gets the included template's parsed document.
        /// </summary>
        internal TemplateDocument Document { get; }

        /// <summary>
        /// Gets optional selected-variable mappings, or <c>null</c> to inherit all variables.
        /// </summary>
        internal IReadOnlyList<VariableMapping>? Mappings { get; }

        /// <summary>
        /// Enumerates calls from the included document.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Document.Calls;
    }

    /// <summary>
    /// Represents a definition-library import with no direct rendered output.
    /// </summary>
    internal sealed class ImportNode : TemplateNode
    {
        /// <summary>
        /// Initializes an import node with its resolved source path.
        /// </summary>
        internal ImportNode(string sourcePath, SourceLocation location) : base(location)
        {
            SourcePath = sourcePath;
        }

        /// <summary>
        /// Gets the absolute imported source path.
        /// </summary>
        internal string SourcePath { get; }
    }

    /// <summary>
    /// Stores one formal definition parameter and optional default expression.
    /// </summary>
    internal sealed record DefinitionParameter(string Name, string? DefaultExpression);

    /// <summary>
    /// Represents a named reusable template definition and its isolated parameter interface.
    /// </summary>
    internal sealed class DefinitionNode : TemplateNode
    {
        /// <summary>
        /// Initializes a named definition with ordered parameters and a parsed body.
        /// </summary>
        internal DefinitionNode(
            string name,
            IReadOnlyList<DefinitionParameter> parameters,
            TemplateDocument body,
            SourceLocation location) : base(location)
        {
            Name = name;
            Parameters = parameters;
            Body = body;
        }

        /// <summary>
        /// Gets the name used to invoke this definition.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Gets the ordered formal parameter declarations.
        /// </summary>
        internal IReadOnlyList<DefinitionParameter> Parameters { get; }

        /// <summary>
        /// Gets the definition's parsed output body.
        /// </summary>
        internal TemplateDocument Body { get; }

        /// <summary>
        /// Enumerates calls nested in the definition body.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Body.Calls;
    }

    /// <summary>
    /// Stores one CALL expression and the parameter it supplies.
    /// </summary>
    internal sealed record CallArgument(string SourceExpression, string Target);

    /// <summary>
    /// Represents a statically named call to a reusable definition.
    /// </summary>
    internal sealed class CallNode : TemplateNode
    {
        /// <summary>
        /// Initializes a definition call with parsed argument mappings.
        /// </summary>
        internal CallNode(
            string definitionName,
            IReadOnlyList<CallArgument> arguments,
            SourceLocation location) : base(location)
        {
            DefinitionName = definitionName;
            Arguments = arguments;
        }

        /// <summary>
        /// Gets the statically resolved definition name.
        /// </summary>
        internal string DefinitionName { get; }

        /// <summary>
        /// Gets the caller expression-to-parameter mappings.
        /// </summary>
        internal IReadOnlyList<CallArgument> Arguments { get; }

        /// <summary>
        /// Enumerates this call for compilation-graph validation.
        /// </summary>
        internal override IEnumerable<CallNode> Calls
        {
            get
            {
                yield return this;
            }
        }
    }
}
