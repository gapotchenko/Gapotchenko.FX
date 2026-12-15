// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Gapotchenko.FX.Math.Intervals.Utils;

static class ReflectionHelper
{
    public static MethodInfo MethodOf<T>(Expression<Func<T>> expression) => ((MethodCallExpression)expression.Body).Method;

    /// <summary>
    /// Invokes the method, throwing an exception of the invoked method as is
    /// rather than wrapped in <see cref="TargetInvocationException"/>.
    /// </summary>
    public static object? InvokeUnwrapped(this MethodInfo method, object? obj, object?[]? parameters)
    {
        try
        {
            return method.Invoke(obj, parameters);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            // Preserve the original stack trace of the inner exception.
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }
}

readonly ref struct MethodOf<TFunc> where TFunc : Delegate
{
    MethodOf(TFunc func)
    {
        m_Method = func.Method;
    }

    public static implicit operator MethodOf<TFunc>(TFunc func)
    {
        ArgumentNullException.ThrowIfNull(func);

        return new MethodOf<TFunc>(func);
    }

    public static implicit operator MethodInfo(MethodOf<TFunc> methodOf) => methodOf.m_Method;

    readonly MethodInfo m_Method;
}
