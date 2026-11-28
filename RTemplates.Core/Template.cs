using RTemplates.Core.TemplateParts;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace RTemplates.Core
{
    public class Template
    {
        private const string StatementStart = "{%";
        private const string ExpressionStart = "{{";
        private const string CommentStart = "{#";
        private const string StatementEnd = "%}";
        private const string ExpressionEnd = "}}";
        private const string CommentEnd = "#}";

        private readonly string _templateRaw;
        private readonly int _textLen;
        private readonly IEnumerable<TemplatePartBase> _templateParts;

        private int textPos;
        private char? currentChar;

        public Template(string templateRaw)
        {
            _templateRaw = templateRaw;
            _textLen = templateRaw.Length;
            SetTextPos(0);

            var parts = new List<TemplatePartBase>();

            do
            {
                var part = ParseNextPart();

                if (part != null)
                    parts.Add(part);
                else
                    break;

            } while (textPos < _textLen);

            _templateParts = parts.ToArray();
        }

        public string Render(Dictionary<string, object>? context)
        {
            var ret = "";

            foreach (var part in _templateParts)
            {
                ret += part.Render(context);
            }

            return ret;
        }

        #region Parser

        private TemplatePartBase ParseNextPart()
        {
            switch (CurrentToken())
            {
                case StatementStart:
                    return ParseStatement();
                case ExpressionStart:
                    return ParseExpression();
                case CommentStart:
                    return ParseComment();
                default:
                    return ParseRaw();
            }
        }

        private RawPart ParseRaw()
        {
            string rawText = "";

            do
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    break;

                rawText += CurrentToken();
                NextToken();

            } while (currentChar != null);

            return new RawPart(rawText);
        }

        private TemplatePartBase ParseStatement()
        {
            if (CurrentToken() != StatementStart)
                throw new TemplateParseException("'{%' expected", textPos);

            NextToken();
            var rawText = "";

            do
            {
                if (CurrentToken() is StatementEnd)
                {
                    NextToken();
                    break;
                }

                rawText += CurrentToken();
                NextToken();
            } while (currentChar != null);

            var statement = rawText.Trim();
            if (!StatementPart.IsStatement(statement, "IF", out var condition))
                throw new TemplateParseException($"Unknown statement '{statement}'", textPos);

            if (string.IsNullOrWhiteSpace(condition))
                throw new TemplateParseException("IF statement requires a condition", textPos);

            var ifStatement = IfStatementPart.Parse(_templateRaw, condition, textPos, out var endPosition);
            SetTextPos(endPosition);
            return ifStatement;
        }

        private ExpressionPart ParseExpression()
        {
            if (CurrentToken() != "{{")
                throw new TemplateParseException("'{{' expected", textPos);

            NextToken();
            string rawText = "";

            do
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    throw new TemplateParseException("'}}' expected", textPos);

                if (CurrentToken() is ExpressionEnd)
                {
                    NextToken();
                    break;
                }

                rawText += CurrentToken();
                NextToken();

            } while (currentChar != null);

            return new ExpressionPart(rawText);
        }

        private CommentPart ParseComment()
        {
            if (CurrentToken() != "{#")
                throw new TemplateParseException("'{#' expected", textPos);

            NextToken();
            string rawText = "";

            do
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    throw new TemplateParseException("'#}' expected", textPos);

                if (CurrentToken() is CommentEnd)
                {
                    NextToken();
                    break;
                }

                rawText += CurrentToken();
                NextToken();

            } while (currentChar != null);

            return new CommentPart(rawText);
        }

        private string? CurrentToken()
        {
            switch (currentChar)
            {
                case '{' when PeekNextChar() == '%':
                    return "{%";
                case '{' when PeekNextChar() == '{':
                    return "{{";
                case '{' when PeekNextChar() == '#':
                    return "{#";
                case '%' when PeekNextChar() == '}':
                    return "%}";
                case '}' when PeekNextChar() == '}':
                    return "}}";
                case '#' when PeekNextChar() == '}':
                    return "#}";
                default:
                    return currentChar?.ToString();
            }
        }

        private void NextToken()
        {
            SetTextPos(textPos + (CurrentToken()?.Length ?? 0));
        }

        private char? PeekNextChar()
        {
            return textPos + 1 < _textLen ? _templateRaw[textPos + 1] : null;
        }

        private void SetTextPos(int pos)
        {
            textPos = pos;
            currentChar = textPos < _textLen ? _templateRaw[textPos] : null;
        }

        #endregion
    }
}
