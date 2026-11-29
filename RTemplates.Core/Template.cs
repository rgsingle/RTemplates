using RTemplates.Core.TemplateParts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RTemplates.Core
{
    /// <summary>
    /// Parses and renders a file-based or nested text template, including shared definition imports.
    /// </summary>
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
        private readonly TemplateCompilation _compilation;

        private int _textPosition;
        private char? _currentChar;

        /// <summary>
        /// Gets the directory used to resolve relative includes and definition imports.
        /// </summary>
        public string? BaseDirectory { get; }

        /// <summary>
        /// Gets the absolute source path for a file-backed template.
        /// </summary>
        internal string? SourcePath { get; }

        /// <summary>
        /// Gets all include and definition files required by this template graph.
        /// </summary>
        public IReadOnlyCollection<string> IncludedFiles => _includedFiles;

        /// <summary>
        /// Loads and compiles a template without external definition imports.
        /// </summary>
        public Template(string templatePath)
            : this(templatePath, new TemplateCompilation(), Array.Empty<string>(), true)
        {
        }

        /// <summary>
        /// Loads and compiles a template with manifest-supplied definition libraries.
        /// </summary>
        public Template(string templatePath, IEnumerable<string>? definitionImports)
            : this(templatePath, new TemplateCompilation(), definitionImports ?? Array.Empty<string>(), true)
        {
        }

        /// <summary>
        /// Loads an included template into an existing compilation graph.
        /// </summary>
        internal Template(string templatePath, TemplateCompilation compilation)
            : this(templatePath, compilation, Array.Empty<string>(), false)
        {
        }

        /// <summary>
        /// Builds a file-backed template and optionally validates its completed definition graph.
        /// </summary>
        private Template(
            string templatePath,
            TemplateCompilation compilation,
            IEnumerable<string> definitionImports,
            bool validateCompilation)
        {
            ArgumentNullException.ThrowIfNull(templatePath);
            _compilation = compilation;

            var fullPath = Path.GetFullPath(templatePath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Template file '{templatePath}' was not found.", fullPath);

            BaseDirectory = Path.GetDirectoryName(fullPath);
            SourcePath = fullPath;
            foreach (var importPath in definitionImports)
                compilation.ImportDefinitionFile(importPath, 0);

            _templateRaw = File.ReadAllText(fullPath);
            _textLen = _templateRaw.Length;
            compilation.BeginSource(fullPath);
            try
            {
                _templateParts = ParseTemplate();
            }
            finally
            {
                compilation.EndSource(fullPath);
            }

            if (validateCompilation)
                compilation.Validate(_templateParts);

            _includedFiles = _templateParts
                .SelectMany(part => part.IncludedFiles)
                .Concat(compilation.Dependencies)
                .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>
        /// Builds a nested template fragment using the same compilation graph as its owner.
        /// </summary>
        private Template(string templateText, string? baseDirectory, TemplateCompilation compilation)
        {
            BaseDirectory = baseDirectory;
            SourcePath = null;
            _templateRaw = templateText;
            _textLen = templateText.Length;
            _compilation = compilation;
            _templateParts = ParseTemplate();
            _includedFiles = _templateParts
                .SelectMany(part => part.IncludedFiles)
                .Distinct(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>
        /// Renders the compiled entry point against the caller-supplied JSON or object context.
        /// </summary>
        public string Render(IReadOnlyDictionary<string, object?>? context)
        {
            return RenderParts(_templateParts, context);
        }

        /// <summary>
        /// Indicates whether this parsed source can be imported as a definition-only library.
        /// </summary>
        internal bool IsDefinitionLibrary =>
            _templateParts.All(part => part is DefinitionStatementPart or ImportStatementPart or CommentPart ||
                part is RawPart rawPart && rawPart.IsWhitespace);

        /// <summary>
        /// Gets calls from the parsed entry tree for compilation validation.
        /// </summary>
        internal IEnumerable<CallStatementPart> DefinitionCalls =>
            _templateParts.SelectMany(part => part.DefinitionCalls);

        /// <summary>
        /// Parses a nested body into parts while retaining the owner's compilation context.
        /// </summary>
        internal static IReadOnlyList<TemplatePartBase> ParseParts(
            string templateText,
            string? baseDirectory,
            TemplateCompilation compilation)
        {
            var template = new Template(templateText, baseDirectory, compilation);
            return template._templateParts;
        }

        /// <summary>
        /// Renders a sequence of parsed fragments in source order.
        /// </summary>
        internal static string RenderParts(IEnumerable<TemplatePartBase> parts, IReadOnlyDictionary<string, object?>? context)
        {
            var rendered = new StringBuilder();
            foreach (var part in parts)
                rendered.Append(part.Render(context));
            return rendered.ToString();
        }

        /// <summary>
        /// Parses the complete source into executable, literal, and expression fragments.
        /// </summary>
        private IReadOnlyList<TemplatePartBase> ParseTemplate()
        {
            SetTextPosition(0);
            var parts = new List<TemplatePartBase>();

            while (_textPosition < _textLen)
                parts.Add(ParseNextPart());

            return parts;
        }

        /// <summary>
        /// Dispatches the next source delimiter to the appropriate fragment parser.
        /// </summary>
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

        /// <summary>
        /// Consumes literal source until the next template delimiter.
        /// </summary>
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

        /// <summary>
        /// Parses and closes a template statement, including nested block statements.
        /// </summary>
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
                _compilation,
                _textPosition,
                out var endPosition);
            SetTextPosition(endPosition);
            return statementPart;
        }

        /// <summary>
        /// Parses an expression delimiter and captures its source expression.
        /// </summary>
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

        /// <summary>
        /// Parses a comment delimiter and discards it from rendered output.
        /// </summary>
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

        /// <summary>
        /// Returns the delimiter token or character at the parser's current position.
        /// </summary>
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

        /// <summary>
        /// Advances to the next token according to the current delimiter width.
        /// </summary>
        private void NextToken()
        {
            SetTextPosition(_textPosition + (CurrentToken()?.Length ?? 0));
        }

        /// <summary>
        /// Peeks at the character after the parser position for delimiter recognition.
        /// </summary>
        private char? PeekNextChar()
        {
            return _textPosition + 1 < _textLen ? _templateRaw[_textPosition + 1] : null;
        }

        /// <summary>
        /// Moves the parser to an absolute source offset and refreshes its current character.
        /// </summary>
        private void SetTextPosition(int position)
        {
            _textPosition = position;
            _currentChar = _textPosition < _textLen ? _templateRaw[_textPosition] : null;
        }
    }
}
