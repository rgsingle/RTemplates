using RTemplates.Core.Lexing;
using System;
using System.Globalization;

namespace RTemplates.Core
{
    /// <summary>
    /// Reports a template syntax or compilation error at a stable source offset.
    /// </summary>
    [Serializable]
    public class TemplateParseException : Exception
    {
        /// <summary>
        /// Gets the zero-based source offset associated with the failure.
        /// </summary>
        public int Position { get; }

        /// <summary>
        /// Initializes a parse failure at a source offset.
        /// </summary>
        public TemplateParseException(string message, int pos) : base(message)
        {
            Position = pos;
        }

        /// <summary>
        /// Initializes a parse failure at a source location.
        /// </summary>
        internal TemplateParseException(string message, SourceLocation location) : base(message)
        {
            Position = location.Offset;
            SourcePath = location.SourcePath;
            Line = location.Line;
            Column = location.Column;
        }

        /// <summary>
        /// Initializes a source-located parse failure and preserves its cause.
        /// </summary>
        internal TemplateParseException(string message, SourceLocation location, Exception ex) : base(message, ex)
        {
            Position = location.Offset;
            SourcePath = location.SourcePath;
            Line = location.Line;
            Column = location.Column;
        }

        /// <summary>
        /// Initializes a parse failure at a source offset and preserves its cause.
        /// </summary>
        public TemplateParseException(string message, int pos, Exception ex) : base(message, ex)
        {
            Position = pos;
        }

        /// <summary>
        /// Gets the originating file when the failure came from file-backed template syntax.
        /// </summary>
        public string? SourcePath { get; }

        /// <summary>
        /// Gets the one-based line when source-location metadata is available.
        /// </summary>
        public int? Line { get; }

        /// <summary>
        /// Gets the one-based column when source-location metadata is available.
        /// </summary>
        public int? Column { get; }

        /// <summary>
        /// Formats the parse message, position, cause, and stack trace for compatibility.
        /// </summary>
        public override string ToString()
        {
            var text = string.Format(CultureInfo.CurrentCulture, "{0} (at index {1})", Message, Position);

            if (InnerException != null)
            {
                text = $"{text} ---> {InnerException}{Environment.NewLine}   --- End of inner exception stack trace ---";
            }

            if (StackTrace != null)
            {
                text = $"{text}{Environment.NewLine}{StackTrace}";
            }

            return text;
        }
    }
}