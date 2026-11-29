using RTemplates.Core.TemplateParts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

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
        private readonly IReadOnlyCollection<string> _includedFiles;

        private int _textPosition;
        private char? _currentChar;

        public string? BaseDirectory { get; }
        internal string? SourcePath { get; }
        public IReadOnlyCollection<string> IncludedFiles => _includedFiles;

        public Template(string templatePath)
        {
            ArgumentNullException.ThrowIfNull(templatePath);

            var fullPath = Path.GetFullPath(templatePath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Template file '{templatePath}' was not found.", fullPath);

            BaseDirectory = Path.GetDirectoryName(fullPath);
            SourcePath = fullPath;
            _templateRaw = File.ReadAllText(fullPath);
            _textLen = _templateRaw.Length;
            _templateParts = ParseTemplate();
            _includedFiles = _templateParts
                .SelectMany(part => part.IncludedFiles)
                .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
                .ToArray();
        }

        private Template(string templateText, string? baseDirectory)
        {
            BaseDirectory = baseDirectory;
            SourcePath = null;
            _templateRaw = templateText;
            _textLen = templateText.Length;
            _templateParts = ParseTemplate();
            _includedFiles = _templateParts
                .SelectMany(part => part.IncludedFiles)
                .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
                .ToArray();
        }

        public string Render(IReadOnlyDictionary<string, object?>? context)
        {
            return RenderParts(_templateParts, context);
        }

        internal static IReadOnlyList<TemplatePartBase> ParseParts(string templateText, string? baseDirectory)
        {
            var template = new Template(templateText, baseDirectory);
            return template._templateParts;
        }

        internal static string RenderParts(IEnumerable<TemplatePartBase> parts, IReadOnlyDictionary<string, object?>? context)
        {
            var rendered = new StringBuilder();
            foreach (var part in parts)
                rendered.Append(part.Render(context));
            return rendered.ToString();
        }

        private IReadOnlyList<TemplatePartBase> ParseTemplate()
        {
            SetTextPosition(0);
            var parts = new List<TemplatePartBase>();

            while (_textPosition < _textLen)
                parts.Add(ParseNextPart());

            return parts;
        }

        private TemplatePartBase ParseNextPart()
        {
            return CurrentToken() switch
            {
                StatementStart => ParseStatement(),
                ExpressionStart => ParseExpression(),
                CommentStart => ParseComment(),
                _ => ParseRaw()
            };
        }

        private RawPart ParseRaw()
        {
            var rawText = new StringBuilder();
            while (_currentChar != null)
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    break;

                rawText.Append(CurrentToken());
                NextToken();
            }

            return new RawPart(rawText.ToString());
        }

        private TemplatePartBase ParseStatement()
        {
            if (CurrentToken() != StatementStart)
                throw new TemplateParseException("'{%' expected", _textPosition);

            NextToken();
            var rawText = new StringBuilder();
            var statementClosed = false;
            while (_currentChar != null)
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    throw new TemplateParseException("'%}' expected", _textPosition);

                if (CurrentToken() == StatementEnd)
                {
                    statementClosed = true;
                    NextToken();
                    break;
                }

                rawText.Append(CurrentToken());
                NextToken();
            }

            if (!statementClosed)
                throw new TemplateParseException("'%}' expected", _textPosition);

            var statementPart = StatementPart.ParseBlock(
                _templateRaw,
                rawText.ToString().Trim(),
                BaseDirectory,
                _textPosition,
                out var endPosition);
            SetTextPosition(endPosition);
            return statementPart;
        }

        private ExpressionPart ParseExpression()
        {
            if (CurrentToken() != ExpressionStart)
                throw new TemplateParseException("'{{' expected", _textPosition);

            NextToken();
            var rawText = new StringBuilder();
            var expressionClosed = false;
            while (_currentChar != null)
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    throw new TemplateParseException("'}}' expected", _textPosition);

                if (CurrentToken() == ExpressionEnd)
                {
                    expressionClosed = true;
                    NextToken();
                    break;
                }

                rawText.Append(CurrentToken());
                NextToken();
            }

            if (!expressionClosed)
                throw new TemplateParseException("'}}' expected", _textPosition);

            return new ExpressionPart(rawText.ToString());
        }

        private CommentPart ParseComment()
        {
            if (CurrentToken() != CommentStart)
                throw new TemplateParseException("'{#' expected", _textPosition);

            NextToken();
            var rawText = new StringBuilder();
            var commentClosed = false;
            while (_currentChar != null)
            {
                if (CurrentToken() is StatementStart or ExpressionStart or CommentStart)
                    throw new TemplateParseException("'#}' expected", _textPosition);

                if (CurrentToken() == CommentEnd)
                {
                    commentClosed = true;
                    NextToken();
                    break;
                }

                rawText.Append(CurrentToken());
                NextToken();
            }

            if (!commentClosed)
                throw new TemplateParseException("'#}' expected", _textPosition);

            return new CommentPart(rawText.ToString());
        }

        private string? CurrentToken()
        {
            return _currentChar switch
            {
                '{' when PeekNextChar() == '%' => StatementStart,
                '{' when PeekNextChar() == '{' => ExpressionStart,
                '{' when PeekNextChar() == '#' => CommentStart,
                '%' when PeekNextChar() == '}' => StatementEnd,
                '}' when PeekNextChar() == '}' => ExpressionEnd,
                '#' when PeekNextChar() == '}' => CommentEnd,
                _ => _currentChar?.ToString()
            };
        }

        private void NextToken()
        {
            SetTextPosition(_textPosition + (CurrentToken()?.Length ?? 0));
        }

        private char? PeekNextChar()
        {
            return _textPosition + 1 < _textLen ? _templateRaw[_textPosition + 1] : null;
        }

        private void SetTextPosition(int position)
        {
            _textPosition = position;
            _currentChar = _textPosition < _textLen ? _templateRaw[_textPosition] : null;
        }
    }
}
