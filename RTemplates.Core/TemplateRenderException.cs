using RTemplates.Core.Lexing;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace RTemplates.Core
{
    /// <summary>
    /// Identifies a position in a template source using zero-based UTF-16 offsets and one-based coordinates.
    /// </summary>
    public sealed record TemplateSourceLocation(string? SourcePath, int Offset, int Line, int Column)
    {
        /// <summary>
        /// Converts an internal source location to its public representation.
        /// </summary>
        internal static TemplateSourceLocation From(SourceLocation location) =>
            new(location.SourcePath, location.Offset, location.Line, location.Column);
    }

    /// <summary>
    /// Identifies an actual include or definition call on the render path.
    /// </summary>
    public sealed record TemplateRenderFrame(string Kind, string Target, TemplateSourceLocation Location);

    /// <summary>
    /// Reports a rendering failure with its source and runtime include/call chain.
    /// </summary>
    public sealed class TemplateRenderException : Exception
    {
        /// <summary>
        /// Wraps an original rendering failure with an immutable diagnostic snapshot.
        /// </summary>
        internal TemplateRenderException(Exception innerException, SourceLocation location, IEnumerable<TemplateRenderFrame> frames)
            : base(FormatMessage(innerException, location), innerException)
        {
            Location = TemplateSourceLocation.From(location);
            Frames = new ReadOnlyCollection<TemplateRenderFrame>(frames.ToArray());
        }

        /// <summary>
        /// Gets the originating source position.
        /// </summary>
        public TemplateSourceLocation Location { get; }

        /// <summary>
        /// Gets actual include and call sites in outermost-to-innermost order.
        /// </summary>
        public IReadOnlyList<TemplateRenderFrame> Frames { get; }

        /// <summary>
        /// Formats the original error with its originating position.
        /// </summary>
        private static string FormatMessage(Exception exception, SourceLocation location) =>
            $"{exception.Message} ({location.SourcePath ?? "<template>"}:{location.Line}:{location.Column})";
    }
}
