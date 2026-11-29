using System;

namespace RTemplates.Core.Lexing
{
    /// <summary>
    /// Associates the exact evaluator input with its offset in the originating source.
    /// </summary>
    internal sealed record SourceExpression(string Text, SourceMap Source, int Offset)
    {
        /// <summary>
        /// Resolves a parser-relative position, falling back to the expression start if invalid.
        /// </summary>
        internal SourceLocation Locate(int relativeOffset = 0) =>
            Source.Locate(Offset + (relativeOffset >= 0 && relativeOffset <= Text.Length ? relativeOffset : 0));
    }
}
