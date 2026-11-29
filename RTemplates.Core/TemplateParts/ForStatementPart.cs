using RTemplates.Core;
using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Repeats a parsed body for a fixed integer upper bound.
    /// </summary>
    internal class ForStatementPart : StatementPart
    {
        private static readonly Regex ForArgumentsPattern = new Regex(
            @"^([A-Za-z_][A-Za-z0-9_]*)\s+IN\s+(.+)$",
            RegexOptions.CultureInvariant);

        private readonly string _iterationVariable;
        private readonly string _upperBoundExpression;
        private readonly IReadOnlyList<TemplatePartBase> _bodyTemplate;

        /// <summary>
        /// Parses the repeated body into the active definition/import compilation.
        /// </summary>
        private ForStatementPart(
            string iterationVariable,
            string upperBoundExpression,
            string body,
            string? baseDirectory,
            TemplateCompilation compilation) : base(
            "FOR " + iterationVariable + " IN " + upperBoundExpression)
        {
            _iterationVariable = iterationVariable;
            _upperBoundExpression = upperBoundExpression;
            _bodyTemplate = Template.ParseParts(body, baseDirectory, compilation);
        }

        /// <summary>
        /// Parses a FOR declaration and locates its matching ENDFOR boundary.
        /// </summary>
        internal static ForStatementPart Parse(
            string templateText,
            string arguments,
            string? baseDirectory,
            TemplateCompilation compilation,
            int bodyStart,
            out int endPosition)
        {
            var match = ForArgumentsPattern.Match(arguments);
            if (!match.Success)
                throw new TemplateParseException("FOR statement must have the form 'FOR variable IN upperBound'", bodyStart);

            var iterationVariable = match.Groups[1].Value;
            var upperBoundExpression = match.Groups[2].Value.Trim();
            var body = new StringBuilder();
            var depth = 1;
            var expectedEnds = new Stack<string>();
            expectedEnds.Push("ENDFOR");
            var segmentStart = bodyStart;

            while (segmentStart < templateText.Length)
            {
                var scannedStatement = ScanNextStatement(templateText, segmentStart, bodyStart, "ENDFOR expected");
                var statementStart = scannedStatement.Start;
                var statementEnd = scannedStatement.End;
                var nestedStatement = scannedStatement.Text;

                body.Append(templateText, segmentStart, statementStart - segmentStart);
                var statementLength = statementEnd - statementStart + 2;

                if (IsBlockStart(nestedStatement))
                {
                    body.Append(templateText, statementStart, statementLength);
                    expectedEnds.Push(ExpectedBlockEnd(nestedStatement));
                    depth++;
                }
                else if (IsStatement(nestedStatement, "ENDFOR", out var endForArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endForArgument))
                        throw new TemplateParseException("ENDFOR does not accept arguments", statementStart);

                    if (depth == 1)
                    {
                        endPosition = statementEnd + 2;
                        return new ForStatementPart(
                            iterationVariable,
                            upperBoundExpression,
                            body.ToString(),
                            baseDirectory,
                            compilation);
                    }

                    body.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else if (IsBlockEnd(nestedStatement, out var endBlockArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endBlockArgument))
                        throw new TemplateParseException("Block end statement does not accept arguments", statementStart);

                    if (depth == 1)
                        throw new TemplateParseException($"Unexpected statement '{nestedStatement}'", statementStart);

                    body.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else if (IsNonBlockStatement(nestedStatement))
                {
                    body.Append(templateText, statementStart, statementLength);
                }
                else
                {
                    if (depth == 1)
                        throw new TemplateParseException($"Unexpected statement '{nestedStatement}' in FOR block", statementStart);

                    body.Append(templateText, statementStart, statementLength);
                }

                segmentStart = statementEnd + 2;
            }

            throw new TemplateParseException("ENDFOR expected", bodyStart);
        }

        /// <summary>
        /// Evaluates the bound and renders one iteration context per index.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context)
        {
            var parser = new ExpressionParser(_upperBoundExpression, context);
            var expression = parser.Parse(typeof(int));
            var upperBound = ExpressionEvaluator.Evaluate(expression);

            if (upperBound is not int iterationCount)
                throw new InvalidOperationException($"FOR upper bound '{_upperBoundExpression}' did not evaluate to an integer.");

            var rendered = new StringBuilder();
            var iterationContext = context == null
                ? new Dictionary<string, object?>()
                : new Dictionary<string, object?>(context);

            for (var iteration = 0; iteration < iterationCount; iteration++)
            {
                iterationContext[_iterationVariable] = iteration;
                rendered.Append(Template.RenderParts(_bodyTemplate, iterationContext));
            }

            return rendered.ToString();
        }

        /// <summary>
        /// Aggregates source dependencies referenced inside the repeated body.
        /// </summary>
        internal override IEnumerable<string> IncludedFiles
        {
            get
            {
                foreach (var part in _bodyTemplate)
                {
                    foreach (var includedFile in part.IncludedFiles)
                        yield return includedFile;
                }
            }
        }

        /// <summary>
        /// Exposes definition calls nested in the repeated body.
        /// </summary>
        internal override IEnumerable<CallStatementPart> DefinitionCalls =>
            _bodyTemplate.SelectMany(part => part.DefinitionCalls);
    }
}
