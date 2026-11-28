using RTemplates.Dynamic.Helpers;
using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace RTemplates.Dynamic
{
    /// <summary>
    /// NumberParser
    /// </summary>
    public static class NumberParser
    {
        private static readonly Regex RegexBinary32 = new("^[01]{1,32}$", RegexOptions.Compiled);
        private static readonly Regex RegexBinary64 = new("^[01]{1,64}$", RegexOptions.Compiled);
        private static readonly char[] Qualifiers = { 'U', 'u', 'L', 'l', 'F', 'f', 'D', 'd', 'M', 'm' };
        private static readonly char[] QualifiersHex = { 'U', 'u', 'L', 'l' };
        private static readonly string[] QualifiersReal = { "F", "f", "D", "d", "M", "m" };

        /// <summary>
        /// Attempts to call the appropriate Type.Parse function.
        /// </summary>
        public static object? ParseNumber(string text, Type type)
        {
            try
            {
                switch (Type.GetTypeCode(TypeHelper.GetNonNullableType(type)))
                {
                    case TypeCode.SByte:
                        return sbyte.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Byte:
                        return byte.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Int16:
                        return short.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.UInt16:
                        return ushort.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Int32:
                        return int.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.UInt32:
                        return uint.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Int64:
                        return long.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.UInt64:
                        return ulong.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Single:
                        return float.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Double:
                        return double.Parse(text, CultureInfo.InvariantCulture);
                    case TypeCode.Decimal:
                        return decimal.Parse(text, CultureInfo.InvariantCulture);
                }
            }
            catch
            {
                return null;
            }

            return null;
        }


        /// <summary>
        /// Tries to parse the text into a IntegerLiteral ConstantExpression.
        /// </summary>
        /// <param name="tokenPosition">The current token position (needed for error reporting).</param>
        /// <param name="text">The text.</param>
        public static ConstantExpression ParseIntegerLiteral(int tokenPosition, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentNullException(nameof(text));

            var textOriginal = text;
            var last = text[text.Length - 1];
            var isNegative = text[0] == '-';
            var isHexadecimal = text.StartsWith(isNegative ? "-0x" : "0x", StringComparison.OrdinalIgnoreCase);
            var isBinary = text.StartsWith(isNegative ? "-0b" : "0b", StringComparison.OrdinalIgnoreCase);
            var qualifiers = isHexadecimal ? QualifiersHex : Qualifiers;

            string? qualifier = null;
            if (qualifiers.Contains(last))
            {
                int pos = text.Length - 1, count = 0;
                while (qualifiers.Contains(text[pos]))
                {
                    ++count;
                    --pos;
                }
                qualifier = text.Substring(text.Length - count, count);
                text = text.Substring(0, text.Length - count);
            }

            if (!isNegative)
            {
                if (isHexadecimal || isBinary)
                {
                    text = text.Substring(2);
                }

                if (isBinary)
                {
                    return ParseAsBinary(tokenPosition, text, isNegative);
                }

                if (!ulong.TryParse(text, isHexadecimal ? NumberStyles.HexNumber : NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong unsignedValue))
                {
                    throw new ExpressionParseException($"Invalid integer literal '{text}'", tokenPosition);
                }

                if (!string.IsNullOrEmpty(qualifier) && qualifier!.Length > 0)
                {
                    if (qualifier == "U" || qualifier == "u")
                    {
                        return Expression.Constant((uint)unsignedValue);
                    }

                    if (qualifier == "L" || qualifier == "l")
                    {
                        return Expression.Constant((long)unsignedValue);
                    }

                    if (QualifiersReal.Contains(qualifier))
                    {
                        return ParseRealLiteral(tokenPosition, text, false, qualifier[0]);
                    }

                    return Expression.Constant(unsignedValue);
                }

                if (unsignedValue <= int.MaxValue)
                {
                    return Expression.Constant((int)unsignedValue);
                }

                if (unsignedValue <= uint.MaxValue)
                {
                    return Expression.Constant((uint)unsignedValue);
                }

                if (unsignedValue <= long.MaxValue)
                {
                    return Expression.Constant((long)unsignedValue);
                }

                return Expression.Constant(unsignedValue);
            }

            if (isHexadecimal || isBinary)
            {
                text = text.Substring(3);
            }

            if (isBinary)
            {
                return ParseAsBinary(tokenPosition, text, isNegative);
            }

            if (!long.TryParse(text, isHexadecimal ? NumberStyles.HexNumber : NumberStyles.Integer, CultureInfo.InvariantCulture, out long value))
            {
                throw new ExpressionParseException($"Invalid integer literal '{text}'", tokenPosition);
            }

            if (isHexadecimal)
            {
                value = -value;
            }

            if (!string.IsNullOrEmpty(qualifier) && qualifier!.Length > 0)
            {
                if (qualifier == "L" || qualifier == "l")
                {
                    return Expression.Constant(value);
                }

                if (QualifiersReal.Contains(qualifier))
                {
                    return ParseRealLiteral(tokenPosition, text, false, qualifier[0]);
                }

                throw new ExpressionParseException("'-' cannot be applied to unsigned integers.", tokenPosition);
            }

            if (value >= int.MinValue && value <= int.MaxValue)
            {
                return Expression.Constant((int)value);
            }

            return Expression.Constant(value);
        }

        /// <summary>
        /// Parse the text into a Real ConstantExpression
        /// </summary>
        /// <param name="text">Text to parse</param>
        /// <param name="stripQualifier">If true, will attempt to strip the qualifier from the end of the 'text' parameter.</param>
        /// <param name="qualifier">Qualifier to use, if 'stripQualifier' is false.</param>
        /// <returns></returns>
        public static ConstantExpression ParseRealLiteral(int tokenPosition, string text, bool stripQualifier, char qualifier = 'd')
        {
            if (stripQualifier)
            {
                var pos = text.Length - 1;
                while (pos >= 0 && Qualifiers.Contains(text[pos]))
                {
                    pos--;
                }

                if (pos < text.Length - 1)
                {
                    qualifier = text[pos + 1];
                    text = text.Substring(0, pos + 1);
                }
            }

            if (qualifier is 'f' or 'F' && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float @float))
            {
                return Expression.Constant(@float);
            }
            else if (qualifier is 'm' or 'M' && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal @decimal))
            {
                return Expression.Constant(@decimal);
            }
            else if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double @double))
            {
                return Expression.Constant(@double);
            }

            throw new ExpressionParseException($"Invalid real literal {text}", tokenPosition);
        }

        private static ConstantExpression ParseAsBinary(int tokenPosition, string text, bool isNegative)
        {
            if (RegexBinary32.IsMatch(text))
            {
                return Expression.Constant((isNegative ? -1 : 1) * Convert.ToInt32(text, 2));
            }

            if (RegexBinary64.IsMatch(text))
            {
                return Expression.Constant((isNegative ? -1 : 1) * Convert.ToInt64(text, 2));
            }

            throw new ExpressionParseException(string.Format("Invalid binary integer literal '{0}'", text), tokenPosition);
        }
    }
}