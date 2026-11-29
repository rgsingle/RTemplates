using RTemplates.Core;
using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Renders the first matching branch in a nested IF/ELSEIF/ELSE block.
    /// </summary>
    internal class IfStatementPart : StatementPart
    {
        /// <summary>
        /// Stores one ELSEIF condition and its parsed branch body.
        /// </summary>
        private sealed class Branch
        {
            /// <summary>
            /// Gets the expression that selects this branch.
            /// </summary>
            internal string Condition { get; }

            /// <summary>
            /// Gets the parsed body rendered when the branch condition is true.
            /// </summary>
            internal IReadOnlyList<TemplatePartBase> TemplateParts { get; }

            /// <summary>
            /// Parses one ELSEIF branch inside the active template compilation.
            /// </summary>
            internal Branch(string condition, string templateText, string? baseDirectory, TemplateCompilation compilation)
            {
                Condition = condition;
                TemplateParts = Template.ParseParts(templateText, baseDirectory, compilation);
            }
        }

        private readonly string _condition;
        private readonly IReadOnlyList<TemplatePartBase> _trueTemplate;
        private readonly IReadOnlyList<Branch> _elseIfBranches;
        private readonly IReadOnlyList<TemplatePartBase>? _elseTemplate;

        /// <summary>
        /// Parses all conditional branch bodies into a single IF statement part.
        /// </summary>
        private IfStatementPart(
            string condition,
            string trueTemplate,
            IReadOnlyList<Branch> elseIfBranches,
            string elseTemplate,
            string? baseDirectory,
            TemplateCompilation compilation) : base("IF " + condition)
        {
            _condition = condition;
            _trueTemplate = Template.ParseParts(trueTemplate, baseDirectory, compilation);
            _elseIfBranches = elseIfBranches;
            _elseTemplate = string.IsNullOrEmpty(elseTemplate)
                ? null
                : Template.ParseParts(elseTemplate, baseDirectory, compilation);
        }

        /// <summary>
        /// Scans an IF block and splits nested ELSEIF and ELSE sections without breaking nested blocks.
        /// </summary>
        internal static IfStatementPart Parse(
            string templateText,
            string condition,
            string? baseDirectory,
            TemplateCompilation compilation,
            int bodyStart,
            out int endPosition)
        {
            var ifTemplate = new StringBuilder();
            var elseTemplate = new StringBuilder();
            var elseIfTemplates = new List<StringBuilder>();
            var elseIfConditions = new List<string>();
            var activeTemplate = ifTemplate;
            var depth = 1;
            var expectedEnds = new Stack<string>();
            expectedEnds.Push("ENDIF");
            var hasElse = false;
            var segmentStart = bodyStart;

            while (segmentStart < templateText.Length)
            {
                var scannedStatement = ScanNextStatement(templateText, segmentStart, bodyStart, "ENDIF expected");
                var statementStart = scannedStatement.Start;
                var statementEnd = scannedStatement.End;
                var nestedStatement = scannedStatement.Text;

                activeTemplate.Append(templateText, segmentStart, statementStart - segmentStart);
                var statementLength = statementEnd - statementStart + 2;

                if (IsBlockStart(nestedStatement))
                {
                    activeTemplate.Append(templateText, statementStart, statementLength);
                    expectedEnds.Push(ExpectedBlockEnd(nestedStatement));
                    depth++;
                }
                else if (IsStatement(nestedStatement, "ELSEIF", out var elseIfCondition))
                {
                    if (string.IsNullOrWhiteSpace(elseIfCondition))
                        throw new TemplateParseException("ELSEIF statement requires a condition", statementStart);

                    if (depth == 1)
                    {
                        if (hasElse)
                            throw new TemplateParseException("ELSEIF cannot follow ELSE", statementStart);

                        elseIfConditions.Add(elseIfCondition);
                        var elseIfTemplate = new StringBuilder();
                        elseIfTemplates.Add(elseIfTemplate);
                        activeTemplate = elseIfTemplate;
                    }
                    else
                    {
                        activeTemplate.Append(templateText, statementStart, statementLength);
                    }
                }
                else if (IsStatement(nestedStatement, "ELSE", out var elseArgument))
                {
                    if (!string.IsNullOrWhiteSpace(elseArgument))
                        throw new TemplateParseException("ELSE does not accept arguments", statementStart);

                    if (depth == 1)
                    {
                        if (hasElse)
                            throw new TemplateParseException("ELSE cannot be repeated", statementStart);

                        activeTemplate = elseTemplate;
                        hasElse = true;
                    }
                    else
                    {
                        activeTemplate.Append(templateText, statementStart, statementLength);
                    }
                }
                else if (IsNonBlockStatement(nestedStatement))
                {
                    activeTemplate.Append(templateText, statementStart, statementLength);
                }
                else if (IsStatement(nestedStatement, "ENDIF", out var endifArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endifArgument))
                        throw new TemplateParseException("ENDIF does not accept arguments", statementStart);

                    if (depth == 1)
                    {
                        var elseIfBranches = new List<Branch>();
                        for (var i = 0; i < elseIfConditions.Count; i++)
                        {
                            elseIfBranches.Add(new Branch(
                                elseIfConditions[i],
                                elseIfTemplates[i].ToString(),
                                baseDirectory,
                                compilation));
                        }

                        endPosition = statementEnd + 2;
                        return new IfStatementPart(
                            condition,
                            ifTemplate.ToString(),
                            elseIfBranches,
                            elseTemplate.ToString(),
                            baseDirectory,
                            compilation);
                    }

                    activeTemplate.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else if (IsBlockEnd(nestedStatement, out var endBlockArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endBlockArgument))
                        throw new TemplateParseException("Block end statement does not accept arguments", statementStart);

                    if (depth == 1)
                        throw new TemplateParseException($"Unexpected statement '{nestedStatement}'", statementStart);

                    activeTemplate.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else
                {
                    throw new TemplateParseException($"Unknown statement '{nestedStatement}'", statementStart);
                }

                segmentStart = statementEnd + 2;
            }

            throw new TemplateParseException("ENDIF expected", bodyStart);
        }

        /// <summary>
        /// Evaluates branches in declaration order and renders only the first matching body.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context)
        {
            if (EvaluateCondition(_condition, context))
                return Template.RenderParts(_trueTemplate, context);

            foreach (var branch in _elseIfBranches)
            {
                if (EvaluateCondition(branch.Condition, context))
                    return Template.RenderParts(branch.TemplateParts, context);
            }

            return _elseTemplate == null
                ? string.Empty
                : Template.RenderParts(_elseTemplate, context);
        }

        /// <summary>
        /// Aggregates source dependencies from every conditional branch.
        /// </summary>
        internal override IEnumerable<string> IncludedFiles
        {
            get
            {
                foreach (var part in _trueTemplate)
                {
                    foreach (var includedFile in part.IncludedFiles)
                        yield return includedFile;
                }

                foreach (var branch in _elseIfBranches)
                {
                    foreach (var part in branch.TemplateParts)
                    {
                        foreach (var includedFile in part.IncludedFiles)
                            yield return includedFile;
                    }
                }

                if (_elseTemplate == null)
                    yield break;
                foreach (var part in _elseTemplate)
                {
                    foreach (var includedFile in part.IncludedFiles)
                        yield return includedFile;
                }
            }
        }

        /// <summary>
        /// Aggregates definition calls from every branch for compile-time validation.
        /// </summary>
        internal override IEnumerable<CallStatementPart> DefinitionCalls =>
            _trueTemplate.SelectMany(part => part.DefinitionCalls)
                .Concat(_elseIfBranches.SelectMany(branch => branch.TemplateParts.SelectMany(part => part.DefinitionCalls)))
                .Concat(_elseTemplate?.SelectMany(part => part.DefinitionCalls) ?? Array.Empty<CallStatementPart>());

        /// <summary>
        /// Evaluates a condition and requires the expression language to produce a Boolean result.
        /// </summary>
        private static bool EvaluateCondition(string condition, IReadOnlyDictionary<string, object?>? context)
        {
            var parser = new ExpressionParser(condition, context);
            var expression = parser.Parse(typeof(bool));
            return ExpressionEvaluator.Evaluate(expression) is true;
        }
    }
}
