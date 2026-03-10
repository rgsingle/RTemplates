using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace RTemplates.Dynamic.Helpers
{
    internal static class MethodFinder
    {
        private class MethodData
        {
            public MethodBase MethodBase { get; set; }
            public ParameterInfo[] Parameters { get; set; }
            public Expression[] Args { get; set; }
        }

        public static Expression CallMethod(Expression? expression, MethodInfo methodToCall, Expression[] args)
        {
            if (!args.OfType<ParameterExpression>().Any(p => p.IsByRef))
            {
                return Expression.Call(expression, methodToCall, args);
            }

            // A list which is used to store all method arguments.
            var newList = new List<Expression>();

            // A list which contains the variable expression for the 'out' parameter, and also contains the returnValue variable.
            var blockList = new List<ParameterExpression>();

            foreach (var arg in args)
            {
                if (arg is ParameterExpression { IsByRef: true } parameterExpression)
                {
                    // Create a variable expression to hold the 'out' parameter.
                    var variable = Expression.Variable(parameterExpression.Type, parameterExpression.Name);

                    newList.Add(variable);
                    blockList.Add(variable);
                }
                else
                {
                    newList.Add(arg);
                }
            }

            // Create a method call expression to call the method
            var methodCall = Expression.Call(expression, methodToCall, newList);

            // Create a variable to hold the return value
            var returnValue = Expression.Variable(methodToCall.ReturnType);

            // Add this return variable to the blockList
            blockList.Add(returnValue);

            // Create the block to return the boolean value.
            var block = Expression.Block(
                blockList.ToArray(),
                Expression.Assign(returnValue, methodCall),
                returnValue
            );

            // Create the lambda expression (note that expression must be a ParameterExpression).
            return Expression.Lambda(block, (ParameterExpression)expression!);
        }


        public static bool ContainsMethod(Type type, string methodName, bool staticAccess = true)
        {
            var flags = BindingFlags.Public | BindingFlags.DeclaredOnly | (staticAccess ? BindingFlags.Static : BindingFlags.Instance);
            return type.FindMembers(MemberTypes.Method, flags, Type.FilterNameIgnoreCase, methodName).Any();
        }

        public static bool ContainsMethod(Type type, string methodName, bool staticAccess, Expression? instance, ref Expression[] args)
        {
            return FindMethod(type, methodName, staticAccess, ref instance, ref args, out _) == 1;
        }

        public static int FindMethod(Type? type, string methodName, bool staticAccess, ref Expression? instance, ref Expression[] args, out MethodBase? method)
        {
            BindingFlags flags = BindingFlags.Public | BindingFlags.DeclaredOnly | (staticAccess ? BindingFlags.Static : BindingFlags.Instance);
            foreach (Type t in SelfAndBaseTypes(type))
            {
                MemberInfo[] members = t.FindMembers(MemberTypes.Method, flags, Type.FilterNameIgnoreCase, methodName);
                int count = FindBestMethodBasedOnArguments(members.Cast<MethodBase>(), ref args, out method);
                if (count != 0)
                {
                    return count;
                }
            }

            method = null;
            return 0;
        }

        public static int FindBestMethodBasedOnArguments(IEnumerable<MethodBase> methods, ref Expression[] args, out MethodBase? method)
        {
            // Passing args by reference is now required with the params array support.
            var inlineArgs = args;

            MethodData[] applicable = methods
                .Select(m => new MethodData { MethodBase = m, Parameters = m.GetParameters() })
                .Where(m => IsApplicable(m, inlineArgs))
                .ToArray();

            if (applicable.Length > 1)
            {
                applicable = applicable.Where(m => applicable.All(n => m == n || FirstIsBetterThanSecond(inlineArgs, m, n))).ToArray();
            }

            if (args.Length == 2 && applicable.Length > 1 && (args[0].Type == typeof(Guid?) || args[1].Type == typeof(Guid?)))
            {
                applicable = applicable.Take(1).ToArray();
            }

            if (applicable.Length == 1)
            {
                var methodData = applicable[0];
                if (methodData.MethodBase is MethodInfo methodInfo)
                {
                    method = methodInfo.GetBaseDefinition();
                }
                else
                {
                    method = methodData.MethodBase;
                }

                if (args.Length == 0 || args.Length != methodData.Args.Length)
                {
                    args = methodData.Args;
                }
                else
                {
                    for (var i = 0; i < args.Length; i++)
                    {
                        if (args[i].Type != methodData.Args[i].Type &&
                            args[i].Type.IsArray && methodData.Args[i].Type.IsArray &&
                            args[i].Type != typeof(string) && methodData.Args[i].Type == typeof(object[]))
                        {
                            args[i] = ExpressionHelper.ConvertAnyArrayToObjectArray(args[i]);
                        }
                        else
                        {
                            args[i] = methodData.Args[i];
                        }
                    }
                }
            }
            else
            {
                method = null;
            }

            return applicable.Length;
        }

        public static int FindIndexer(Type type, Expression[] args, out MethodBase? method)
        {
            foreach (var t in SelfAndBaseTypes(type))
            {
                var members = t.GetDefaultMembers();
                if (members.Length != 0)
                {
                    IEnumerable<MethodBase> methods = members.OfType<PropertyInfo>().
                        Select(p => (MethodBase?)p.GetGetMethod()).
                        OfType<MethodBase>();

                    var count = FindBestMethodBasedOnArguments(methods, ref args, out method);
                    if (count != 0)
                    {
                        return count;
                    }
                }
            }

            method = null;
            return 0;
        }

        public static bool TryGetOverloadedEqualityOperator(TokenId tokenId, ref Expression left, ref Expression right, ref Expression[] args)
        {
            if (tokenId is TokenId.DoubleEqual or TokenId.Equal)
            {
                const string method = "op_Equality";
                return ContainsMethod(left.Type, method, true, null, ref args) ||
                       ContainsMethod(right.Type, method, true, null, ref args);
            }

            if (tokenId is TokenId.ExclamationEqual or TokenId.LessGreater)
            {
                const string method = "op_Inequality";
                return ContainsMethod(left.Type, method, true, null, ref args) ||
                       ContainsMethod(right.Type, method, true, null, ref args);
            }

            return false;
        }

        public static bool TryGetOverloadedImplicitOperator(TokenId tokenId, ref Expression left, ref Expression right)
        {
            const string methodName = "op_Implicit";
            if (tokenId is not (TokenId.Ampersand or TokenId.DoubleAmpersand or TokenId.Bar or TokenId.DoubleBar))
            {
                return false;
            }

            Expression? expression = null;
            var overloadedImplicitOperatorFound = false;

            // If the left is not a boolean, try to find the "op_Implicit" method on the left which takes the left as parameter and returns a boolean.
            if (left.Type != typeof(bool))
            {
                var args = new[] { left };
                if (MethodFinder.FindMethod(left.Type, methodName, true, ref expression, ref args, out var methodBase) > 0 && methodBase is MethodInfo methodInfo && methodInfo.ReturnType == typeof(bool))
                {
                    left = Expression.Call(methodInfo, left);
                    overloadedImplicitOperatorFound = true;
                }
            }

            // If the right is not a boolean, try to find the "op_Implicit" method on the right which takes the right as parameter and returns a boolean.
            if (right.Type != typeof(bool))
            {
                var args = new[] { right };
                if (MethodFinder.FindMethod(right.Type, methodName, true, ref expression, ref args, out var methodBase) > 0 && methodBase is MethodInfo methodInfo && methodInfo.ReturnType == typeof(bool))
                {
                    right = Expression.Call(methodInfo, right);
                    overloadedImplicitOperatorFound = true;
                }
            }

            return overloadedImplicitOperatorFound;
        }


        private static bool IsApplicable(MethodData method, Expression[] args)
        {
            bool isParamArray = method.Parameters.Length > 0 && method.Parameters.Last().IsDefined(typeof(ParamArrayAttribute), false);

            // if !paramArray, the number of parameter must be equal
            // if paramArray, the last parameter is optional
            if ((!isParamArray && method.Parameters.Length != args.Length) ||
                (isParamArray && method.Parameters.Length - 1 > args.Length))
            {
                return false;
            }

            Expression[] promotedArgs = new Expression[method.Parameters.Length];
            for (int i = 0; i < method.Parameters.Length; i++)
            {
                if (isParamArray && i == method.Parameters.Length - 1)
                {
                    if (method.Parameters.Length == args.Length + 1
                        || (method.Parameters.Length == args.Length && args[i] is ConstantExpression constantExpression && constantExpression.Value == null))
                    {
                        promotedArgs[promotedArgs.Length - 1] = Expression.Constant(null, method.Parameters.Last().ParameterType);
                    }
                    else if (method.Parameters.Length == args.Length && method.Parameters.Last().ParameterType == args.Last().Type)
                    {
                        promotedArgs[promotedArgs.Length - 1] = args.Last();
                    }
                    else
                    {
                        var paramType = method.Parameters.Last().ParameterType;
                        var paramElementType = paramType.GetElementType()!;

                        var arrayInitializerExpressions = new List<Expression>();

                        for (int j = method.Parameters.Length - 1; j < args.Length; j++)
                        {
                            var promotedExpression = ExpressionPromoter.Promote(args[j], paramElementType, false, true);
                            if (promotedExpression == null)
                            {
                                return false;
                            }

                            arrayInitializerExpressions.Add(promotedExpression);
                        }

                        var paramExpression = Expression.NewArrayInit(paramElementType, arrayInitializerExpressions);

                        promotedArgs[promotedArgs.Length - 1] = paramExpression;
                    }
                }
                else
                {
                    var methodParameter = method.Parameters[i];
                    if (methodParameter.IsOut && args[i] is ParameterExpression parameterExpression)
                    {
                        if (!parameterExpression.IsByRef)
                        {
                            return false;
                        }

                        promotedArgs[i] = Expression.Parameter(methodParameter.ParameterType, methodParameter.Name);
                    }
                    else
                    {
                        var promotedExpression = ExpressionPromoter.Promote(args[i], methodParameter.ParameterType, false, true);
                        if (promotedExpression == null)
                        {
                            return false;
                        }

                        promotedArgs[i] = promotedExpression;
                    }
                }
            }

            method.Args = promotedArgs;
            return true;
        }

        private static bool FirstIsBetterThanSecond(Expression[] args, MethodData first, MethodData second)
        {
            // If args count is 0 -> parameterless method is better than a method with parameters
            if (args.Length == 0)
            {
                return first.Parameters.Length == 0 && second.Parameters.Length != 0;
            }

            var better = false;
            for (var i = 0; i < args.Length; i++)
            {
                var result = CompareConversions(args[i].Type, first.Parameters[i].ParameterType, second.Parameters[i].ParameterType);

                switch (result)
                {
                    // If second is better, return false
                    case 1:
                        return false;

                    // If first is better, return true
                    case -1:
                        return true;

                    // If both are same, just set better to true and continue
                    default:
                        better = true;
                        break;
                }
            }

            return better;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="source"></param>
        /// <param name="first"></param>
        /// <param name="second"></param>
        /// <returns>'-1' if 'first' is better than 'second', '1' if 'second is better than 'first', '0' otherwise.</returns>
        private static int CompareConversions(Type source, Type first, Type second)
        {
            if (first == second)
            {
                return 0;
            }
            if (source == first)
            {
                return -1;
            }
            if (source == second)
            {
                return 1;
            }

            var firstIsCompatibleWithSecond = TypeHelper.IsCompatibleWith(first, second);
            var secondIsCompatibleWithFirst = TypeHelper.IsCompatibleWith(second, first);

            if (firstIsCompatibleWithSecond && !secondIsCompatibleWithFirst)
            {
                return -1;
            }
            if (secondIsCompatibleWithFirst && !firstIsCompatibleWithSecond)
            {
                return 1;
            }

            if (TypeHelper.IsSignedIntegralType(first) && TypeHelper.IsUnsignedIntegralType(second))
            {
                return -1;
            }
            if (TypeHelper.IsSignedIntegralType(second) && TypeHelper.IsUnsignedIntegralType(first))
            {
                return 1;
            }

            return 0;
        }

        private static IEnumerable<Type> SelfAndBaseTypes(Type? type)
        {
            if (type?.GetTypeInfo().IsInterface == true)
            {
                var types = new List<Type>();
                AddInterfaces(types, type);
                return types;
            }

            return SelfAndBaseClasses(type);
        }

        private static IEnumerable<Type> SelfAndBaseClasses(Type? type)
        {
            while (type != null)
            {
                yield return type;
                type = type.GetTypeInfo().BaseType;
            }
        }

        private static void AddInterfaces(ICollection<Type> types, Type type)
        {
            if (!types.Contains(type))
            {
                types.Add(type);
                foreach (var interfaceType in type.GetInterfaces())
                {
                    AddInterfaces(types, interfaceType);
                }
            }
        }
    }
}