using RTemplates.Dynamic.Helpers;
using RTemplates.Dynamic.SupportedOperands;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace RTemplates.Dynamic
{
    public class ExpressionParser
    {
        private const char NumberDecimalSeparator = '.';
        private static readonly char[] EscapeCharacters = ['\\', 'a', 'b', 'f', 'n', 'r', 't', 'v'];

        private readonly string _text;
        private readonly IDictionary<string, object> _variables;
        private readonly IDictionary<string, object> _internalKeywords;
        private readonly int _textLen;
        private int _textPos;
        private char _ch;
        private Token currentToken;

        public ExpressionParser(string expression, IDictionary<string, object>? variables)
        {
            _text = expression;
            _textLen = _text.Length;
            _variables = variables ?? new Dictionary<string, object>();

            _internalKeywords = new Dictionary<string, object>()
            {
                { "true", Expression.Constant(true) },
                { "false", Expression.Constant(false) },
                { "null", Expression.Constant(null) },
            };

            SetTextPos(0);
            NextToken();
        }

        public Expression Parse(Type? resultType)
        {
            int pos = _textPos;

            Expression? expr = ParseOrOperator();

            // Cast to result type
            if (resultType != null)
            {
                if ((expr = ExpressionPromoter.Promote(expr, resultType, true, false)) == null)
                {
                    throw ParseError("Expression of type '{0}' expected", TypeHelper.GetTypeName(resultType));
                }
            }

            ValidateToken(TokenId.End);

            return expr;
        }

        // Or operator
        // - ||
        // - Or
        // - OrElse
        private Expression ParseOrOperator()
        {
            Expression left = ParseAndOperator();
            while (currentToken.Id == TokenId.DoubleBar)
            {
                Token op = currentToken;
                NextToken();

                Expression right = ParseAndOperator();
                // TODO
                //ExpressionPromoter.CheckAndPromoteOperands(typeof(ILogicalSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                left = Expression.OrElse(left, right);
            }
            return left;
        }

        // And operator
        // - &&
        // - And
        // - AndAlso
        private Expression ParseAndOperator()
        {
            Expression left = ParseLogicalAndOrOperator();
            while (currentToken.Id == TokenId.DoubleAmpersand)
            {
                Token op = currentToken;
                NextToken();

                Expression right = ParseLogicalAndOrOperator();
                // TODO
                //ExpressionPromoter.CheckAndPromoteOperands(typeof(ILogicalSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                left = Expression.AndAlso(left, right);
            }
            return left;
        }

        // &, | bitwise operators
        private Expression ParseLogicalAndOrOperator()
        {
            Expression left = ParseComparisonOperator();

            var leftType = left.Type;

            while (currentToken.Id is TokenId.Ampersand or TokenId.Bar)
            {
                Token op = currentToken;
                NextToken();
                Expression right = ParseComparisonOperator();

                if (left.Type.GetTypeInfo().IsEnum || right.Type.GetTypeInfo().IsEnum)
                {
                    throw new NotImplementedException($"Operator '{op.Text}' not supported for enumerators.");
                }

                if (left.Type == typeof(string) || right.Type == typeof(string))
                {
                    throw new NotImplementedException($"Operator '{op.Text}' not supported for strings. For string concatenation, use '+' operator.");
                }

                switch (op.Id)
                {
                    case TokenId.Ampersand:
                        ExpressionHelper.ConvertNumericTypeToBiggestCommonTypeForBinaryOperator(ref left, ref right);
                        left = Expression.And(left, right);
                        break;

                    case TokenId.Bar:
                        ExpressionHelper.ConvertNumericTypeToBiggestCommonTypeForBinaryOperator(ref left, ref right);
                        left = Expression.Or(left, right);
                        break;
                }
            }

            return left;
        }

        // =, ==, !=, <>, >, >=, <, <= operators
        private Expression ParseComparisonOperator()
        {
            Expression left = ParseShiftOperator();
            while (currentToken.Id.IsComparisonOperator())
            {
                ConstantExpression? constantExpr;
                TypeConverter typeConverter;

                Token op = currentToken;
                NextToken();

                Expression right = ParseShiftOperator();

                //var isEquality = op.Id.IsEqualityOperator();

                //if (isEquality && (!left.Type.GetTypeInfo().IsValueType && !right.Type.GetTypeInfo().IsValueType || left.Type == typeof(Guid) && right.Type == typeof(Guid)))
                //{
                //    // If left or right is NullLiteral, just continue. Else check if the types differ.
                //    if (!(ExpressionHelper.IsNullConstantExpression(left) || ExpressionHelper.IsNullConstantExpression(right)) && left.Type != right.Type)
                //    {
                //        //if ((left.Type == typeof(object) || right.Type == typeof(object)) && _expressionHelper.TryConvertTypes(ref left, ref right))
                //        //{
                //        //    // # TODO
                //        //}
                //        //else 
                //        if (left.Type.IsAssignableFrom(right.Type) || TypeHelper.HasImplicitConversion(right.Type, left.Type))
                //        {
                //            right = Expression.Convert(right, left.Type);
                //        }
                //        else if (right.Type.IsAssignableFrom(left.Type) || TypeHelper.HasImplicitConversion(left.Type, right.Type))
                //        {
                //            left = Expression.Convert(left, right.Type);
                //        }
                //        else
                //        {
                //            throw ParseError("Operator '{0}' incompatible with operand types '{1}' and '{2}'", op.Text, left, right);
                //        }
                //    }
                //}
                //else if (TypeHelper.IsEnumType(left.Type) || TypeHelper.IsEnumType(right.Type))
                //{
                //    throw new NotImplementedException("Comparing enumerators not implemented!");

                //    //if (left.Type != right.Type)
                //    //{
                //    //    Expression? e;
                //    //    if ((e = ExpressionPromoter.Promote(right, left.Type, true, false)) != null)
                //    //    {
                //    //        right = e;
                //    //    }
                //    //    else if ((e = ExpressionPromoter.Promote(left, right.Type, true, false)) != null)
                //    //    {
                //    //        left = e;
                //    //    }
                //    //    else if (TypeHelper.IsEnumType(left.Type))
                //    //    {
                //    //        if (right is ConstantExpression constantExprRight)
                //    //        {
                //    //            right = ParseEnumToConstantExpression(op.Pos, left.Type, constantExprRight);
                //    //        }
                //    //        else if (ExpressionHelper.TryUnwrapAsConstantExpression(right, out var unwrappedConstantExprRight))
                //    //        {
                //    //            right = ParseEnumToConstantExpression(op.Pos, left.Type, unwrappedConstantExprRight);
                //    //        }
                //    //    }
                //    //    else if (TypeHelper.IsEnumType(right.Type))
                //    //    {
                //    //        if (left is ConstantExpression constantExprLeft)
                //    //        {
                //    //            left = ParseEnumToConstantExpression(op.Pos, right.Type, constantExprLeft);
                //    //        }
                //    //        else if (ExpressionHelper.TryUnwrapAsConstantExpression(left, out var unwrappedConstantExprLeft))
                //    //        {
                //    //            left = ParseEnumToConstantExpression(op.Pos, right.Type, unwrappedConstantExprLeft);
                //    //        }
                //    //    }
                //    //    else
                //    //    {
                //    //        throw ParseError("Operator '{0}' incompatible with operand types '{1}' and '{2}'", op.Text, left, right);
                //    //    }
                //    //}
                //}
                //else if ((constantExpr = right as ConstantExpression) != null && constantExpr.Value is string stringValueR && (typeConverter = TypeConverterHelper.GetConverter(left.Type)) != null && typeConverter.CanConvertFrom(right.Type))
                //{
                //    right = Expression.Constant(typeConverter.ConvertFromInvariantString(stringValueR), left.Type);
                //}
                //else if ((constantExpr = left as ConstantExpression) != null && constantExpr.Value is string stringValueL && (typeConverter = TypeConverterHelper.GetConverter(right.Type)) != null && typeConverter.CanConvertFrom(left.Type))
                //{
                //    left = Expression.Constant(typeConverter.ConvertFromInvariantString(stringValueL), right.Type);
                //}
                //else if (ExpressionHelper.TryUnwrapAsValue<string>(right, out var unwrappedStringValueR) && (typeConverter = TypeConverterHelper.GetConverter(left.Type)) != null && typeConverter.CanConvertFrom(right.Type))
                //{
                //    right = Expression.Constant(typeConverter.ConvertFromInvariantString(unwrappedStringValueR), left.Type);
                //}
                //else if (ExpressionHelper.TryUnwrapAsValue<string>(left, out var unwrappedStringValueL) && (typeConverter = TypeConverterHelper.GetConverter(right.Type)) != null && typeConverter.CanConvertFrom(left.Type))
                //{
                //    left = Expression.Constant(typeConverter.ConvertFromInvariantString(unwrappedStringValueL), right.Type);
                //}
                //else
                //{
                //    bool typesAreSameAndImplementCorrectInterface = false;
                //    if (left.Type == right.Type)
                //    {
                //        var interfaces = left.Type.GetInterfaces().Where(x => x.GetTypeInfo().IsGenericType);
                //        if (isEquality)
                //        {
                //            typesAreSameAndImplementCorrectInterface = interfaces.Any(x => x.GetGenericTypeDefinition() == typeof(IEquatable<>));
                //        }
                //        else
                //        {
                //            typesAreSameAndImplementCorrectInterface = interfaces.Any(x => x.GetGenericTypeDefinition() == typeof(IComparable<>));
                //        }
                //    }

                //    if (!typesAreSameAndImplementCorrectInterface)
                //    {
                //        if ((TypeHelper.IsClass(left.Type) || TypeHelper.IsStruct(left.Type)) && right is ConstantExpression)
                //        {
                //            if (TypeHelper.HasImplicitConversion(left.Type, right.Type))
                //            {
                //                left = Expression.Convert(left, right.Type);
                //            }
                //            else if (TypeHelper.HasImplicitConversion(right.Type, left.Type))
                //            {
                //                right = Expression.Convert(right, left.Type);
                //            }
                //        }
                //        else if ((TypeHelper.IsClass(right.Type) || TypeHelper.IsStruct(right.Type)) && left is ConstantExpression)
                //        {
                //            if (TypeHelper.HasImplicitConversion(right.Type, left.Type))
                //            {
                //                right = Expression.Convert(right, left.Type);
                //            }
                //            else if (TypeHelper.HasImplicitConversion(left.Type, right.Type))
                //            {
                //                left = Expression.Convert(left, right.Type);
                //            }
                //        }
                //        else
                //        {
                //            // TODO
                //            // CheckAndPromoteOperands(isEquality ? typeof(IEqualitySignatures) : typeof(IRelationalSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                //        }
                //    }
                //}

                switch (op.Id)
                {
                    case TokenId.Equal:
                    case TokenId.DoubleEqual:
                        left = ExpressionHelper.Equal(left, right);
                        break;
                    case TokenId.ExclamationEqual:
                    case TokenId.LessGreater:
                        left = ExpressionHelper.NotEqual(left, right);
                        break;
                    case TokenId.GreaterThan:
                        left = ExpressionHelper.GreaterThan(left, right);
                        break;
                    case TokenId.GreaterThanEqual:
                        left = ExpressionHelper.GreaterThanEqual(left, right);
                        break;
                    case TokenId.LessThan:
                        left = ExpressionHelper.LessThan(left, right);
                        break;
                    case TokenId.LessThanEqual:
                        left = ExpressionHelper.LessThanEqual(left, right);
                        break;
                }
            }

            return left;
        }

        // <<, >> operators
        private Expression ParseShiftOperator()
        {
            Expression left = ParseAddition();

            while (currentToken.Id == TokenId.DoubleLessThan || currentToken.Id == TokenId.DoubleGreaterThan)
            {
                Token op = currentToken;
                NextToken();

                Expression right = ParseAddition();
                switch (op.Id)
                {
                    case TokenId.DoubleLessThan:
                        // TODO:
                        //CheckAndPromoteOperands(typeof(IShiftSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                        left = Expression.LeftShift(left, right);
                        break;
                    case TokenId.DoubleGreaterThan:
                        // TODO:
                        //CheckAndPromoteOperands(typeof(IShiftSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                        left = Expression.RightShift(left, right);
                        break;
                }
            }
            return left;
        }

        // +, - operators
        private Expression ParseAddition()
        {
            Expression left = ParseArithmetic();
            while (currentToken.Id is TokenId.Plus or TokenId.Minus)
            {
                Token op = currentToken;
                NextToken();

                Expression right = ParseArithmetic();
                switch (op.Id)
                {
                    case TokenId.Plus:
                        if (left.Type == typeof(string) || right.Type == typeof(string))
                        {
                            left = ExpressionHelper.StringConcat(left, right);
                        }
                        else
                        {
                            ExpressionPromoter.CheckAndPromoteOperands(typeof(IArithmeticSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                            left = ExpressionHelper.Add(left, right);
                        }
                        break;

                    case TokenId.Minus:
                        ExpressionPromoter.CheckAndPromoteOperands(typeof(IArithmeticSignatures), op.Id, op.Text, ref left, ref right, op.Pos);
                        left = ExpressionHelper.Subtract(left, right);
                        break;
                }
            }
            return left;
        }

        // *, /, %, mod operators
        private Expression ParseArithmetic()
        {
            Expression left = ParseUnary();
            while (currentToken.Id is TokenId.Asterisk or TokenId.Slash or TokenId.Percent)
            {
                Token op = currentToken;
                NextToken();

                Expression right = ParseUnary();
                ExpressionPromoter.CheckAndPromoteOperands(typeof(IArithmeticSignatures), op.Id, op.Text, ref left, ref right, op.Pos);

                switch (op.Id)
                {
                    case TokenId.Asterisk:
                        left = Expression.Multiply(left, right);
                        break;

                    case TokenId.Slash:
                        left = Expression.Divide(left, right);
                        break;

                    case TokenId.Percent:
                        left = Expression.Modulo(left, right);
                        break;
                }
            }
            return left;
        }

        private Expression ParseUnary()
        {
            if (currentToken.Id == TokenId.Minus || currentToken.Id == TokenId.Exclamation)
            {
                Token op = currentToken;

                NextToken();

                if (op.Id == TokenId.Minus && currentToken.Id is TokenId.IntegerLiteral or TokenId.RealLiteral)
                {
                    currentToken.Text = "-" + currentToken.Text;
                    currentToken.Pos = op.Pos;
                    return ParsePrimary();
                }

                throw new NotImplementedException();

                // TODO:
                //Expression expr = ParseUnary();

                //if (op.Id == TokenId.Minus)
                //{
                //    CheckAndPromoteOperand(typeof(INegationSignatures), op.Text, ref expr, op.Pos);
                //    expr = Expression.Negate(expr);
                //}
                //else
                //{
                //    CheckAndPromoteOperand(typeof(INotSignatures), op.Text, ref expr, op.Pos);
                //    expr = Expression.Not(expr);
                //}

                //return expr;
            }

            return ParsePrimary();
        }


        private Expression ParsePrimary()
        {
            var expr = ParsePrimaryStart();
            // TODO
            //ExpressionHelper.WrapConstantExpression(ref expr);

            while (true)
            {
                if (currentToken.Id == TokenId.Dot)
                {
                    NextToken();
                    expr = ParseMemberAccess(null, expr);
                }
                else if (currentToken.Id == TokenId.NullPropagation)
                {
                    throw new NotSupportedException("null propagating operator not supported");
                }
                else if (currentToken.Id == TokenId.OpenBracket)
                {
                    expr = ParseElementAccess(expr);
                }
                else
                {
                    break;
                }
            }

            return expr;
        }

        private Expression ParsePrimaryStart()
        {
            switch (currentToken.Id)
            {
                case TokenId.Identifier:
                    return ParseIdentifier();

                case TokenId.StringLiteral:
                    return ParseStringLiteral();

                case TokenId.IntegerLiteral:
                    return ParseIntegerLiteral();

                case TokenId.RealLiteral:
                    return ParseRealLiteral();

                case TokenId.OpenParen:
                    return ParseParenExpression();

                default:
                    throw ParseError("Expression expected");
            }
        }

        private Expression ParseStringLiteral()
        {
            ValidateToken(TokenId.StringLiteral);

            var text = currentToken.Text;
            var parsedStringValue = StringParser.ParseStringAndUnescape(text, currentToken.Pos);

            if (currentToken.Text[0] == '\'')
            {
                if (parsedStringValue.Length > 1)
                {
                    throw ParseError("Character literal must contain exactly one character");
                }

                NextToken();
                return Expression.Constant(parsedStringValue[0]);
            }

            NextToken();

            // TODO
            //if (_parsingConfig.SupportCastingToFullyQualifiedTypeAsString && !forceParseAsString && parsedStringValue.Length > 2 && parsedStringValue.Contains('.'))
            //{
            //    // Try to resolve this string as a type
            //    if (_typeFinder.TryFindTypeByName(parsedStringValue, null, false, out var type))
            //    {
            //        return type;
            //    }
            //}

            // While the next token is also a string, keep concatenating these strings and get next token
            while (currentToken.Id == TokenId.StringLiteral)
            {
                text += currentToken.Text;
                NextToken();
            }

            parsedStringValue = StringParser.ParseStringAndUnescape(text, currentToken.Pos);

            return Expression.Constant(parsedStringValue);
        }

        private Expression ParseIntegerLiteral()
        {
            ValidateToken(TokenId.IntegerLiteral);

            string text = currentToken.Text;
            var tokenPosition = currentToken.Pos;

            NextToken();

            return NumberParser.ParseIntegerLiteral(tokenPosition, text);
        }

        private Expression ParseRealLiteral()
        {
            ValidateToken(TokenId.RealLiteral);

            var text = currentToken.Text;
            var tokenPosition = currentToken.Pos;

            NextToken();

            return NumberParser.ParseRealLiteral(tokenPosition, text, true, text[text.Length - 1]);
        }

        private Expression ParseParenExpression()
        {
            ValidateToken(TokenId.OpenParen, "'(' expected");
            NextToken();

            Expression e = ParseOrOperator();

            ValidateToken(TokenId.CloseParen, "')' or operator expected");
            NextToken();

            return e;
        }

        private Expression ParseIdentifier()
        {
            ValidateToken(TokenId.Identifier);

            if (TypeFinder.TryFindTypeByName(currentToken.Text, out var type))
            {
                NextToken();
                ValidateToken(TokenId.Dot, "'.' or '(' or string literal expected");
                NextToken();

                return ParseMemberAccess(type, null);
            }
            else if (_variables.TryGetValue(currentToken.Text, out var value) ||
                _internalKeywords.TryGetValue(currentToken.Text, out value))
            {
                var expr = value as Expression;

                if (expr == null)
                {
                    expr = Expression.Constant(value);
                }

                NextToken();

                return expr;
            }

            throw ParseError("Unknown identifier '{0}'", currentToken.Text);
        }

        private Expression ParseMemberAccess(Type? type, Expression? expression, string? id = null)
        {
            var errorPos = currentToken.Pos;

            // In case the expression is not null and the type is null, get the type from the expression.
            if (expression != null)
            {
                type ??= expression.Type;
            }

            // In case the id is not defined, get it and move the TextParser forward.
            if (id == null)
            {
                ValidateToken(TokenId.Identifier, "Identifier expected");

                id = currentToken.Text;
                NextToken();
            }

            // Method Call
            if (currentToken.Id == TokenId.OpenParen)
            {
                NextToken();

                Expression[] args = currentToken.Id != TokenId.CloseParen ? ParseArguments() : [];

                ValidateToken(TokenId.CloseParen, "')' or ',' expected");
                NextToken();

                switch (MethodFinder.FindMethod(type, id, expression == null, ref expression, ref args, out var methodBase))
                {
                    case 0:
                        throw ParseError("No applicable method '{0}' exists in type '{1}'", id, TypeHelper.GetTypeName(type));

                    case 1:
                        var method = (MethodInfo)methodBase!;
                        MethodInfo methodToCall = method;

                        if (method.IsGenericMethod)
                        {
                            var genericParameters = method.GetParameters().Where(p => p.ParameterType.IsGenericParameter);
                            var typeArguments = genericParameters.Select(a => args[a.Position].Type);
                            methodToCall = method.MakeGenericMethod(typeArguments.ToArray());
                        }

                        return MethodFinder.CallMethod(expression, methodToCall, args);

                    default:
                        throw ParseError("Ambiguous invocation of method '{0}' in type '{1}'", id, TypeHelper.GetTypeName(type));
                }
            }

            // Nested Enum
            if (TypeHelper.TryParseEnum(id, type, out var enumValue))
            {
                return Expression.Constant(enumValue);
            }

            // Property or Field Access
            if (TypeHelper.TryFindPropertyOrField(type!, id, expression, out var propertyOrFieldExpression))
            {
                return propertyOrFieldExpression;
            }

            // This could be enum like "A.B.C.MyEnum.Value1".
            //
            // Or it's a nested (static) class with a
            // - static property like "NestedClass.MyProperty"
            // - static method like "NestedClass.MyMethod"
            if (currentToken.Id is TokenId.Dot)
            {
                return ParseAsEnumOrNestedClass(id);
            }

            throw ParseError("No property or field '{0}' exists in type '{1}'", id, TypeHelper.GetTypeName(type));
        }

        private Expression ParseAsEnumOrNestedClass(string id)
        {
            var parts = new List<string> { id };

            while (currentToken.Id is TokenId.Dot)
            {
                if (currentToken.Id is TokenId.Dot)
                {
                    parts.Add(currentToken.Text);
                    NextToken();
                }

                if (currentToken.Id == TokenId.Identifier)
                {
                    parts.Add(currentToken.Text);
                    NextToken();
                }
            }

            var typeAsString = string.Concat(parts.Take(parts.Count - 2).ToArray());
            if (!TypeFinder.TryFindTypeByName(typeAsString, out var type))
            {
                throw ParseError("Type '{0}' not found", typeAsString);
            }

            var isEnum = TypeHelper.IsEnumType(type);

            var identifier = parts.LastOrDefault();
            if (identifier == null)
            {
                if (isEnum)
                {
                    throw ParseError("Enum type '{0}' not found", typeAsString);
                }

                throw ParseError("Unknown identifier '{0}'", typeAsString);
            }

            if (isEnum)
            {
                if (TypeHelper.TryParseEnum(identifier, type, out var enumValue))
                {
                    return Expression.Constant(enumValue);
                }

                throw ParseError("Enum value '{0}' is not defined in enum type '{1}'", identifier, typeAsString);
            }

            return ParseMemberAccess(type, null, identifier);
        }

        private Expression ParseElementAccess(Expression expr)
        {
            ValidateToken(TokenId.OpenBracket, "'[' expected");
            NextToken();

            Expression[] args = ParseArguments();
            ValidateToken(TokenId.CloseBracket, "']' or ',' expected");
            NextToken();

            if (expr.Type.IsArray)
            {
                if (expr.Type.GetArrayRank() != 1 || args.Length != 1)
                {
                    throw ParseError("Indexing of multi-dimensional arrays is not supported");
                }

                var indexExpression = ExpressionPromoter.Promote(args[0], typeof(int), true, false);

                if (indexExpression == null)
                {
                    throw ParseError("Array index must be an integer expression");
                }

                return Expression.ArrayIndex(expr, indexExpression);
            }

            switch (MethodFinder.FindIndexer(expr.Type, args, out var mb))
            {
                case 0:
                    throw ParseError("No applicable indexer exists in type '{0}' with {1} parameters", TypeHelper.GetTypeName(expr.Type), args.Length);

                case 1:
                    var indexMethod = (MethodInfo)mb!;
                    var indexMethodArguments = indexMethod.GetParameters();

                    var indexArgumentExpressions = new Expression[args.Length];
                    for (var i = 0; i < indexMethodArguments.Length; ++i)
                    {
                        var indexParameterType = indexMethodArguments[i].ParameterType;
                        indexArgumentExpressions[i] = indexParameterType != args[i].Type
                            ? Expression.Convert(args[i], indexParameterType)
                            : args[i];
                    }

                    return Expression.Call(expr, indexMethod, indexArgumentExpressions);

                default:
                    throw ParseError("Ambiguous invocation of indexer in type '{0}'", TypeHelper.GetTypeName(expr.Type));
            }
        }

        private Expression[] ParseArguments()
        {
            var argList = new List<Expression>();

            while (true)
            {
                var argumentExpression = ParseOrOperator();

                // TODO
                //ExpressionHelper.WrapConstantExpression(ref argumentExpression);

                argList.Add(argumentExpression);

                if (currentToken.Id != TokenId.Comma)
                {
                    break;
                }

                NextToken();
            }

            return argList.ToArray();
        }

        private ExpressionParseException ParseError(string format, params object[] args)
        {
            return new ExpressionParseException(string.Format(CultureInfo.CurrentCulture, format, args), _textPos);
        }

        #region Text Parser

        private void NextToken()
        {
            while (char.IsWhiteSpace(_ch))
            {
                NextChar();
            }

            TokenId tokenId;
            var tokenPos = _textPos;

            switch (_ch)
            {
                case '!':
                    NextChar();
                    if (_ch == '=')
                    {
                        NextChar();
                        tokenId = TokenId.ExclamationEqual;
                    }
                    else
                    {
                        tokenId = TokenId.Exclamation;
                    }
                    break;

                case '%':
                    NextChar();
                    tokenId = TokenId.Percent;
                    break;

                case '&':
                    NextChar();
                    if (_ch == '&')
                    {
                        NextChar();
                        tokenId = TokenId.DoubleAmpersand;
                    }
                    else
                    {
                        tokenId = TokenId.Ampersand;
                    }
                    break;

                case '(':
                    NextChar();
                    tokenId = TokenId.OpenParen;
                    break;

                case ')':
                    NextChar();
                    tokenId = TokenId.CloseParen;
                    break;

                case '{':
                    NextChar();
                    tokenId = TokenId.OpenCurlyParen;
                    break;

                case '}':
                    NextChar();
                    tokenId = TokenId.CloseCurlyParen;
                    break;

                case '*':
                    NextChar();
                    tokenId = TokenId.Asterisk;
                    break;

                case '+':
                    NextChar();
                    tokenId = TokenId.Plus;
                    break;

                case ',':
                    NextChar();
                    tokenId = TokenId.Comma;
                    break;

                case '-':
                    NextChar();
                    tokenId = TokenId.Minus;
                    break;

                case '.':
                    NextChar();
                    tokenId = TokenId.Dot;
                    break;

                case '/':
                    NextChar();
                    tokenId = TokenId.Slash;
                    break;

                case ':':
                    NextChar();
                    tokenId = TokenId.Colon;
                    break;

                case '<':
                    NextChar();
                    if (_ch == '=')
                    {
                        NextChar();
                        tokenId = TokenId.LessThanEqual;
                    }
                    else if (_ch == '>')
                    {
                        NextChar();
                        tokenId = TokenId.LessGreater;
                    }
                    else if (_ch == '<')
                    {
                        NextChar();
                        tokenId = TokenId.DoubleLessThan;
                    }
                    else
                    {
                        tokenId = TokenId.LessThan;
                    }
                    break;

                case '=':
                    NextChar();
                    if (_ch == '=')
                    {
                        NextChar();
                        tokenId = TokenId.DoubleEqual;
                    }
                    else if (_ch == '>')
                    {
                        NextChar();
                        tokenId = TokenId.Lambda;
                    }
                    else
                    {
                        tokenId = TokenId.Equal;
                    }
                    break;

                case '>':
                    NextChar();
                    if (_ch == '=')
                    {
                        NextChar();
                        tokenId = TokenId.GreaterThanEqual;
                    }
                    else if (_ch == '>')
                    {
                        NextChar();
                        tokenId = TokenId.DoubleGreaterThan;
                    }
                    else
                    {
                        tokenId = TokenId.GreaterThan;
                    }
                    break;

                case '?':
                    NextChar();
                    if (_ch == '?')
                    {
                        NextChar();
                        tokenId = TokenId.NullCoalescing;
                    }
                    else if (_ch == '.')
                    {
                        NextChar();
                        tokenId = TokenId.NullPropagation;
                    }
                    else
                    {
                        tokenId = TokenId.Question;
                    }
                    break;

                case '[':
                    NextChar();
                    tokenId = TokenId.OpenBracket;
                    break;

                case ']':
                    NextChar();
                    tokenId = TokenId.CloseBracket;
                    break;

                case '|':
                    NextChar();
                    if (_ch == '|')
                    {
                        NextChar();
                        tokenId = TokenId.DoubleBar;
                    }
                    else
                    {
                        tokenId = TokenId.Bar;
                    }
                    break;

                case '"':
                case '\'':
                    var quoteIsBalanced = false;
                    var quote = _ch;

                    NextChar();

                    while (_textPos < _textLen && _ch != quote)
                    {
                        var nextChar = PeekNextChar();

                        if (_ch == '\\')
                        {
                            if (EscapeCharacters.Contains(nextChar))
                            {
                                NextChar();
                            }

                            if (nextChar == '"')
                            {
                                NextChar();
                            }
                        }

                        NextChar();

                        if (_ch == quote)
                        {
                            quoteIsBalanced = !quoteIsBalanced;
                        }
                    }

                    if (_textPos == _textLen && !quoteIsBalanced)
                    {
                        throw ParseError("Unterminated string literal");
                    }

                    NextChar();

                    tokenId = TokenId.StringLiteral;
                    break;

                default:
                    if (char.IsLetter(_ch) || _ch is '@' or '_' or '$' or '^' or '~')
                    {
                        do
                        {
                            NextChar();
                        } while (char.IsLetterOrDigit(_ch) || _ch == '_');
                        tokenId = TokenId.Identifier;
                        break;
                    }

                    if (char.IsDigit(_ch))
                    {
                        tokenId = TokenId.IntegerLiteral;
                        do
                        {
                            NextChar();
                        } while (char.IsDigit(_ch));

                        bool binaryInteger = false;
                        if (_ch is 'B' or 'b')
                        {
                            NextChar();
                            ValidateBinaryChar();
                            do
                            {
                                NextChar();
                            } while (IsZeroOrOne(_ch));

                            binaryInteger = true;
                        }

                        if (binaryInteger)
                        {
                            break;
                        }

                        var isHexInteger = false;
                        if (_ch is 'X' or 'x')
                        {
                            NextChar();
                            ValidateHexChar();
                            do
                            {
                                NextChar();
                            } while (IsHexChar(_ch));

                            isHexInteger = true;
                        }

                        if (_ch is 'U' or 'L' or 'u' or 'l')
                        {
                            NextChar();
                            if (_ch is 'L' or 'l')
                            {
                                if (_text[_textPos - 1] is 'U' or 'u')
                                {
                                    NextChar();
                                }
                                else
                                {
                                    throw ParseError("Invalid integer literal qualifier '{0}'", _text.Substring(_textPos - 1, 2));
                                }
                            }
                            ValidateExpression();
                            break;
                        }

                        if (isHexInteger)
                        {
                            break;
                        }

                        if (_ch == NumberDecimalSeparator)
                        {
                            tokenId = TokenId.RealLiteral;
                            NextChar();
                            ValidateDigit();
                            do
                            {
                                NextChar();
                            } while (char.IsDigit(_ch));
                        }

                        if (_ch is 'E' or 'e')
                        {
                            tokenId = TokenId.RealLiteral;
                            NextChar();
                            if (_ch is '+' or '-')
                            {
                                NextChar();
                            }

                            ValidateDigit();
                            do
                            {
                                NextChar();
                            } while (char.IsDigit(_ch));
                        }

                        if (_ch is 'F' or 'f')
                        {
                            NextChar();
                        }

                        if (_ch is 'D' or 'd')
                        {
                            NextChar();
                        }

                        if (_ch is 'M' or 'm')
                        {
                            NextChar();
                        }

                        break;
                    }

                    if (_textPos == _textLen)
                    {
                        tokenId = TokenId.End;
                        break;
                    }

                    throw ParseError("Syntax error '{0}'", _ch);
            }

            currentToken.Pos = tokenPos;
            currentToken.Text = _text.Substring(tokenPos, _textPos - tokenPos);
            currentToken.Id = tokenId;
        }

        private char PeekNextChar()
        {
            return _textPos + 1 < _textLen ? _text[_textPos + 1] : '\0';
        }

        private void SetTextPos(int pos)
        {
            _textPos = pos;
            _ch = _textPos < _textLen ? _text[_textPos] : '\0';
        }

        private void NextChar()
        {
            if (_textPos < _textLen)
            {
                _textPos++;
            }
            _ch = _textPos < _textLen ? _text[_textPos] : '\0';
        }

        private void ValidateToken(TokenId tokenId, string? errorMessage = null)
        {
            if (currentToken.Id != tokenId)
            {
                throw ParseError(errorMessage ?? "Syntax error");
            }
        }

        private void ValidateExpression()
        {
            if (char.IsLetterOrDigit(_ch))
            {
                throw ParseError("Expression expected");
            }
        }

        private void ValidateDigit()
        {
            if (!char.IsDigit(_ch))
            {
                throw ParseError("Digit expected");
            }
        }

        private void ValidateHexChar()
        {
            if (!IsHexChar(_ch))
            {
                throw ParseError("Hexadecimal character expected");
            }
        }

        private void ValidateBinaryChar()
        {
            if (!IsZeroOrOne(_ch))
            {
                throw ParseError("Binary character expected");
            }
        }

        private static bool IsHexChar(char c)
        {
            if (char.IsDigit(c))
            {
                return true;
            }

            if (c <= '\x007f')
            {
                c |= (char)0x20;
                return c is >= 'a' and <= 'f';
            }

            return false;
        }

        private static bool IsZeroOrOne(char c)
        {
            return c is '0' or '1';
        }

        #endregion
    }
}
