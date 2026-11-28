using RTemplates.Core.TemplateParts;
using System;
using System.Collections.Generic;
using System.IO;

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
        private readonly IReadOnlyList<TemplatePartBase> _templateParts;

        private int textPos;
        private char? currentChar;

        public string? BaseDirectory { get; }

        public Template(string templatePath)
        {
            ArgumentNullException.ThrowIfNull(templatePath);

            var fullPath = Path.GetFullPath(templatePath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Template file '{templatePath}' was not found.", fullPath);

            BaseDirectory = Path.GetDirectoryName(fullPath);
            _templateRaw = File.ReadAllText(fullPath);
            _textLen = _templateRaw.Length;
            _templateParts = ParseTemplate();
        }

        private Template(string templateText, string? baseDirectory)
        {
            BaseDirectory = baseDirectory;
            _templateRaw = templateText;
            _textLen = templateText.Length;
            _templateParts = ParseTemplate();
        }

        public string Render(Dictionary<string, object>? context)
        {
            return RenderParts(_templateParts, context);
        }

        internal static IReadOnlyList<TemplatePartBase> ParseParts(string templateText, string? baseDirectory)
        {
            var template = new Template(templateText, baseDirectory);
            return template._templateParts;
        }

        internal static string RenderParts(IEnumerable<TemplatePartBase> parts, Dictionary<string, object>? context)
        {
            var rendered = "";
            foreach (var part in parts)
                rendered += part.Render(context);
            return rendered;
        }

        #region Parser


            private IReadOnlyList<TemplatePartBase> ParseTemplate()
            {
                SetTextPos(0);
                var parts = new List<TemplatePartBase>();

                do
                {
                    var part = ParseNextPart();

                    if (part == null)
                        break;

                    parts.Add(part);
                } while (textPos < _textLen);

                return parts;
            }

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
                    if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                        throw new TemplateParseException("'%}' expected", textPos);

                    if (CurrentToken() is StatementEnd)
                    {
                        NextToken();
                        break;
                    }

                    rawText += CurrentToken();
                    NextToken();
                } while (currentChar != null);

                var statementPart = StatementPart.ParseBlock(
                    _templateRaw,
                    rawText.Trim(),
                    BaseDirectory,
                    textPos,
                    out var endPosition);
                SetTextPos(endPosition);

                return statementPart;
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
