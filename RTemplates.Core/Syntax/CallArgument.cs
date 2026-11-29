namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Stores one CALL expression and the parameter it supplies.
    /// </summary>
    internal sealed record CallArgument(string SourceExpression, string Target);
}
