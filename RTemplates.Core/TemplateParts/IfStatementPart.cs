using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace RTemplates.Core.TemplateParts
{
    internal class IfStatementPart : StatementPart
    {
        private sealed class Branch
        {
            internal string Condition { get; }
            internal Template Template { get; }

            internal Branch(string condition, string templateText)
            {
                Condition = condition;
                Template = new Template(templateText);
            }
        }

        private readonly string _condition;
        private readonly Template _trueTemplate;
        private readonly IReadOnlyList<Branch> _elseIfBranches;
        private readonly Template? _elseTemplate;

        private IfStatementPart(
            string condition,
            string trueTemplate,
            IReadOnlyList<Branch> elseIfBranches,
            string elseTemplate) : base("IF " + condition)
        {
            _condition = condition;
            _trueTemplate = new Template(trueTemplate);
            _elseIfBranches = elseIfBranches;
            _elseTemplate = string.IsNullOrEmpty(elseTemplate)
                ? null
                : new Template(elseTemplate);
        }

        internal static IfStatementPart Parse(
            string templateText,
            string condition,
            int bodyStart,
            out int endPosition)
        {
            var ifTemplate = new StringBuilder();
            var elseTemplate = new StringBuilder();
            var elseIfTemplates = new List<StringBuilder>();
            var elseIfConditions = new List<string>();
            var activeTemplate = ifTemplate;
            var depth = 1;
            var hasElse = false;
            var segmentStart = bodyStart;

            while (segmentStart < templateText.Length)
            {
                var statementStart = templateText.IndexOf("{%", segmentStart, StringComparison.Ordinal);
                if (statementStart < 0)
                    throw new TemplateParseException("ENDIF expected", bodyStart);

                activeTemplate.Append(templateText, segmentStart, statementStart - segmentStart);

                var statementEnd = templateText.IndexOf("%}", statementStart + 2, StringComparison.Ordinal);
                if (statementEnd < 0)
                    throw new TemplateParseException("'%}' expected", statementStart);

                var nestedStatement = templateText.Substring(statementStart + 2, statementEnd - statementStart - 2).Trim();
                var statementLength = statementEnd - statementStart + 2;

                if (IsBlockStart(nestedStatement))
                {
                    activeTemplate.Append(templateText, statementStart, statementLength);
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
                else if (IsStatement(nestedStatement, "ENDIF", out var endifArgument))
                {
                    if (!string.IsNullOrWhiteSpace(endifArgument))
                        throw new TemplateParseException("ENDIF does not accept arguments", statementStart);

                    if (depth == 1)
                    {
                        var elseIfBranches = new List<Branch>();
                        for (var i = 0; i < elseIfConditions.Count; i++)
                        {
                            elseIfBranches.Add(new Branch(elseIfConditions[i], elseIfTemplates[i].ToString()));
                        }

                        endPosition = statementEnd + 2;
                        return new IfStatementPart(
                            condition,
                            ifTemplate.ToString(),
                            elseIfBranches,
                            elseTemplate.ToString());
                    }

                    activeTemplate.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else if (IsBlockEnd(nestedStatement, out var endBlockArgument))
                {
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

        internal override string Render(Dictionary<string, object>? context)
        {
            if (EvaluateCondition(_condition, context))
                return _trueTemplate.Render(context);

            foreach (var branch in _elseIfBranches)
            {
                if (EvaluateCondition(branch.Condition, context))
                    return branch.Template.Render(context);
            }

            return _elseTemplate?.Render(context) ?? string.Empty;
        }

        private static bool EvaluateCondition(string condition, Dictionary<string, object>? context)
        {
            var parser = new ExpressionParser(condition, context);
            var expression = parser.Parse(typeof(bool));
            var result = Expression.Lambda(expression).Compile().DynamicInvoke();
            return result is true;
        }
    }
}
