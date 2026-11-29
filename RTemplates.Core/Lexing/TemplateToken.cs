namespace RTemplates.Core.Lexing
{
    /// <summary>
    /// Stores one lexed delimiter or literal text segment and its source location.
    /// </summary>
    internal sealed record TemplateToken(
        TemplateTokenKind Kind,
        string Text,
        SourceLocation Location,
        SourceMap Source);
}
