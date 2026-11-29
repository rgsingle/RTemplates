namespace RTemplates.Core.Lexing
{
    /// <summary>
    /// Locates a token or parsed node in an originating template source.
    /// </summary>
    internal readonly record struct SourceLocation(
        string? SourcePath,
        int Offset,
        int Line,
        int Column,
        int Length);
}
