using System;
using System.Collections.Generic;

namespace RTemplates.Core
{
    /// <summary>
    /// Identifies a lexical template token without assigning execution behavior to it.
    /// </summary>
    internal enum TemplateTokenKind
    {
        Text,
        Expression,
        Statement,
        Comment
    }

    /// <summary>
    /// Locates a token or parsed node in an originating template source.
    /// </summary>
    internal readonly record struct SourceLocation(
        string? SourcePath,
        int Offset,
        int Line,
        int Column,
        int Length);

    /// <summary>
    /// Stores one lexed delimiter or literal text segment and its source location.
    /// </summary>
    internal sealed record TemplateToken(
        TemplateTokenKind Kind,
        string Text,
        SourceLocation Location);

    /// <summary>
    /// Converts template source into located delimiter-aware tokens without parsing statements.
    /// </summary>
    internal sealed class TemplateLexer
    {
        private const string StatementStart = "{%";
        private const string ExpressionStart = "{{";
        private const string CommentStart = "{#";

        private readonly string _source;
        private readonly string? _sourcePath;

        /// <summary>
        /// Initializes a lexer for one complete template source.
        /// </summary>
        internal TemplateLexer(string source, string? sourcePath)
        {
            _source = source;
            _sourcePath = sourcePath;
        }

        /// <summary>
        /// Lexes the source into text and delimited tokens in source order.
        /// </summary>
        internal IReadOnlyList<TemplateToken> Lex()
        {
            var tokens = new List<TemplateToken>();
            var position = 0;

            while (position < _source.Length)
            {
                var delimiterStart = FindNextDelimiter(position);
                if (delimiterStart > position)
                {
                    var text = _source[position..delimiterStart];
                    tokens.Add(new TemplateToken(
                        TemplateTokenKind.Text,
                        text,
                        CreateLocation(position, text.Length)));
                }
                else if (delimiterStart < 0)
                {
                    var text = _source[position..];
                    tokens.Add(new TemplateToken(
                        TemplateTokenKind.Text,
                        text,
                        CreateLocation(position, text.Length)));
                    break;
                }

                position = delimiterStart;
                tokens.Add(LexDelimited(ref position));
            }

            return tokens;
        }

        /// <summary>
        /// Locates the next supported opening delimiter.
        /// </summary>
        private int FindNextDelimiter(int start)
        {
            var statement = _source.IndexOf(StatementStart, start, StringComparison.Ordinal);
            var expression = _source.IndexOf(ExpressionStart, start, StringComparison.Ordinal);
            var comment = _source.IndexOf(CommentStart, start, StringComparison.Ordinal);
            var result = -1;
            if (statement >= 0)
                result = statement;
            if (expression >= 0 && (result < 0 || expression < result))
                result = expression;
            if (comment >= 0 && (result < 0 || comment < result))
                result = comment;
            return result;
        }

        /// <summary>
        /// Lexes a statement, expression, or comment through its matching closing delimiter.
        /// </summary>
        private TemplateToken LexDelimited(ref int position)
        {
            var start = position;
            var (kind, closing, expectedMessage) = _source.AsSpan(start).StartsWith(StatementStart)
                ? (TemplateTokenKind.Statement, "%}", "'%}' expected")
                : _source.AsSpan(start).StartsWith(ExpressionStart)
                    ? (TemplateTokenKind.Expression, "}}", "'}}' expected")
                    : (TemplateTokenKind.Comment, "#}", "'#}' expected");
            position += 2;

            var contentStart = position;
            while (position < _source.Length)
            {
                if (_source.AsSpan(position).StartsWith(closing, StringComparison.Ordinal))
                {
                    var tokenLength = position + 2 - start;
                    var content = _source[contentStart..position];
                    position += 2;
                    return new TemplateToken(kind, content, CreateLocation(start, tokenLength));
                }

                if (_source.AsSpan(position).StartsWith(StatementStart, StringComparison.Ordinal) ||
                    _source.AsSpan(position).StartsWith(ExpressionStart, StringComparison.Ordinal) ||
                    _source.AsSpan(position).StartsWith(CommentStart, StringComparison.Ordinal))
                {
                    throw CreateException(expectedMessage, position);
                }

                position++;
            }

            throw CreateException(expectedMessage, position);
        }

        /// <summary>
        /// Creates a source location including human-readable line and column coordinates.
        /// </summary>
        private SourceLocation CreateLocation(int offset, int length)
        {
            var line = 1;
            var column = 1;
            for (var index = 0; index < offset && index < _source.Length; index++)
            {
                if (_source[index] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }

            return new SourceLocation(_sourcePath, offset, line, column, length);
        }

        /// <summary>
        /// Creates a parse exception with an offset and available source identity.
        /// </summary>
        private TemplateParseException CreateException(string message, int position)
        {
            var location = CreateLocation(position, 0);
            return new TemplateParseException(message, location);
        }
    }
}
