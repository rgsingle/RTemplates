namespace RTemplates.Core.Lexing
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
}
