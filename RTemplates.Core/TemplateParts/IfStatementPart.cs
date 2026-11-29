using RTemplates.Core;
using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Text;

namespace RTemplates.Core.TemplateParts
{
    internal class IfStatementPart : StatementPart
    {
        private sealed class Branch
        {
            internal string Condition { get; }
            internal IReadOnlyList<TemplatePartBase> TemplateParts { get; }

            internal Branch(string condition, string templateText, string? baseDirectory)
            {
                Condition = condition;
                TemplateParts = Template.ParseParts(templateText, baseDirectory);
            }
        }

        private readonly string _condition;
        private readonly IReadOnlyList<TemplatePartBase> _trueTemplate;
        private readonly IReadOnlyList<Branch> _elseIfBranches;
        private readonly IReadOnlyList<TemplatePartBase>? _elseTemplate;

        private IfStatementPart(
            string condition,
            string trueTemplate,
            IReadOnlyList<Branch> elseIfBranches,
            string elseTemplate,
            string? baseDirectory) : base("IF " + condition)
        {
            _condition = condition;
            _trueTemplate = Template.ParseParts(trueTemplate, baseDirectory);
            _elseIfBranches = elseIfBranches;
            _elseTemplate = string.IsNullOrEmpty(elseTemplate)
                ? null
                : Template.ParseParts(elseTemplate, baseDirectory);
        }

        internal static IfStatementPart Parse(
            string templateText,
            string condition,
            string? baseDirectory,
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
                else if (IsStatement(nestedStatement, "INCLUDE", out _))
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
                                baseDirectory));
                        }

                        endPosition = statementEnd + 2;
                        return new IfStatementPart(
                            condition,
                            ifTemplate.ToString(),
                            elseIfBranches,
                            elseTemplate.ToString(),
                            baseDirectory);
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

        private static bool EvaluateCondition(string condition, IReadOnlyDictionary<string, object?>? context)
        {
            var parser = new ExpressionParser(condition, context);
            var expression = parser.Parse(typeof(bool));
            return ExpressionEvaluator.Evaluate(expression) is true;
        }
    }
}
