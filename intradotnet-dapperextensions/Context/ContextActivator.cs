using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Creates <typeparamref name="TDapperContext"/> instances using the best available constructor.
    /// </summary>
    /// <typeparam name="TDapperContext">The type of the Dapper context to create.</typeparam>
    /// <remarks>
    /// The factory delegate is built once per closed <typeparamref name="TDapperContext"/> type and
    /// cached in a static field. Reflection is only used during that one-time initialization;
    /// resolving a context afterwards is a compiled delegate call.
    /// <para>
    /// When multiple public constructors accept <see cref="DapperContextOptions"/>, the constructor marked
    /// with <see cref="ActivatorUtilitiesConstructorAttribute"/> is preferred; otherwise the constructor with
    /// the most parameters is used. The attribute is only considered on constructors that accept
    /// <see cref="DapperContextOptions"/>; constructors without that parameter are not used for constructor
    /// injection. If multiple constructors are marked with the attribute or have the same number of parameters,
    /// resolution throws an <see cref="InvalidOperationException"/> asking the consumer to mark the preferred
    /// constructor. If the richest constructor's dependencies cannot be resolved, resolution fails; mark a
    /// simpler constructor with the attribute or register the dependencies.
    /// </para>
    /// </remarks>
    internal static class ContextActivator<TDapperContext>
        where TDapperContext : class, IDapperContext
    {
        private static readonly string ContextTypeName =
            typeof(TDapperContext).FullName ?? typeof(TDapperContext).Name;

        // ResolveServiceMethod must be initialized before Factory because CreateFactory uses it
        // while building the compiled delegate (static field initializers run in textual order).
        private static readonly MethodInfo ResolveServiceMethod =
            typeof(ContextActivator<TDapperContext>).GetMethod(
                nameof(ResolveService),
                BindingFlags.NonPublic | BindingFlags.Static)!;

        // A static field on a generic type is initialized once per closed type, and the CLR
        // guarantees thread-safe initialization. The constructor inspection and factory
        // creation below therefore happen only once for each context type.
        private static readonly Func<IServiceProvider, DapperContextOptions, TDapperContext> Factory =
            CreateFactorySafe();

        /// <summary>
        /// Creates a context instance using the cached factory.
        /// </summary>
        /// <param name="provider">The service provider used to resolve constructor dependencies.</param>
        /// <param name="options">The validated options for the context.</param>
        /// <returns>The created context.</returns>
        public static TDapperContext Create(IServiceProvider provider, DapperContextOptions options)
            => Factory(provider, options);

        private static Func<IServiceProvider, DapperContextOptions, TDapperContext> CreateFactorySafe()
        {
            try
            {
                return CreateFactory();
            }
            catch (Exception exception)
            {
                // Never let factory construction fail inside the static initializer (which would
                // surface as a TypeInitializationException); defer the error to resolution time.
                return (provider, options) => throw new InvalidOperationException(
                    $"Could not create Dapper context '{ContextTypeName}': {exception.Message}",
                    exception);
            }
        }

        private static Func<IServiceProvider, DapperContextOptions, TDapperContext> CreateFactory()
        {
            // Abstract context types and interfaces cannot be instantiated. Return a delegate that
            // throws a clear message when the context is resolved rather than letting
            // Activator.CreateInstance throw.
            if (typeof(TDapperContext).IsAbstract)
            {
                return (provider, options) => throw new InvalidOperationException(
                    $"Could not create Dapper context '{ContextTypeName}' because it is abstract or an interface.");
            }

            // Prefer constructor injection: a public constructor that accepts DapperContextOptions
            // (optionally alongside other services resolved from dependency injection).
            List<ConstructorInfo> optionsConstructors = typeof(TDapperContext).GetConstructors()
                .Where(constructor => constructor.GetParameters()
                    .Any(parameter => parameter.ParameterType == typeof(DapperContextOptions)))
                .ToList();

            if (optionsConstructors.Count > 0)
            {
                ConstructorInfo? selectedConstructor = SelectConstructor(optionsConstructors, out string? error);

                if (selectedConstructor is null)
                {
                    // Return a delegate that throws when the context is resolved rather than throwing
                    // from CreateFactory. An exception in the static initializer would surface as a
                    // TypeInitializationException and hide the useful error message.
                    return (provider, options) => throw new InvalidOperationException(error);
                }

                return CreateOptionsConstructorFactory(selectedConstructor);
            }

            // Backward compatibility: contexts written before constructor injection existed only
            // have a parameterless constructor. Construct them and apply the options the same way
            // the library always has.
            if (typeof(TDapperContext).GetConstructor(Type.EmptyTypes) != null)
            {
                return (provider, options) =>
                {
                    TDapperContext context = Activator.CreateInstance<TDapperContext>()!;
                    context.Configure(options);
                    return context;
                };
            }

            // Neither constructor shape is available. Return a delegate that throws a clear
            // message when the context is resolved rather than failing inside the static
            // initializer (which would surface as a TypeInitializationException).
            return (provider, options) => throw new InvalidOperationException(
                $"Could not create Dapper context '{ContextTypeName}'. " +
                $"Add a public constructor accepting {nameof(DapperContextOptions)} or a public parameterless constructor.");
        }

        private static ConstructorInfo? SelectConstructor(
            List<ConstructorInfo> optionsConstructors,
            out string? error)
        {
            error = null;

            // Honor [ActivatorUtilitiesConstructor] among constructors that accept DapperContextOptions.
            List<ConstructorInfo> preferredConstructors = optionsConstructors
                .Where(constructor => constructor.IsDefined(typeof(ActivatorUtilitiesConstructorAttribute), inherit: false))
                .ToList();

            if (preferredConstructors.Count == 1)
            {
                return preferredConstructors[0];
            }

            if (preferredConstructors.Count > 1)
            {
                error = $"Multiple constructors on Dapper context '{ContextTypeName}' are marked with " +
                        $"[{nameof(ActivatorUtilitiesConstructorAttribute)}]. Mark only one constructor as preferred.";
                return null;
            }

            // Otherwise prefer the constructor with the most parameters (the richest injectable
            // constructor). ActivatorUtilities itself throws when multiple constructors accept the
            // provided arguments, so select one explicitly and build the factory for it below.
            int maxParameterCount = optionsConstructors.Max(constructor => constructor.GetParameters().Length);
            List<ConstructorInfo> richestConstructors = optionsConstructors
                .Where(constructor => constructor.GetParameters().Length == maxParameterCount)
                .ToList();

            if (richestConstructors.Count == 1)
            {
                return richestConstructors[0];
            }

            error = $"Multiple public constructors on Dapper context '{ContextTypeName}' accept " +
                    $"{nameof(DapperContextOptions)} with the same number of parameters. " +
                    $"Mark the preferred constructor with [{nameof(ActivatorUtilitiesConstructorAttribute)}] " +
                    "or remove the ambiguity.";
            return null;
        }

        private static Func<IServiceProvider, DapperContextOptions, TDapperContext> CreateOptionsConstructorFactory(
            ConstructorInfo constructor)
        {
            ParameterInfo[] parameters = constructor.GetParameters();
            ParameterExpression providerParameter = Expression.Parameter(typeof(IServiceProvider), "provider");
            ParameterExpression optionsParameter = Expression.Parameter(typeof(DapperContextOptions), "options");
            Expression[] arguments = new Expression[parameters.Length];

            // Inspect constructor parameter metadata once and build a compiled delegate that
            // invokes the selected constructor directly. This avoids ActivatorUtilities'
            // constructor-ambiguity rules and per-resolution reflection lookups.
            for (int i = 0; i < parameters.Length; i++)
            {
                ParameterInfo parameter = parameters[i];
                Type parameterType = parameter.ParameterType;

                if (parameterType == typeof(DapperContextOptions))
                {
                    arguments[i] = optionsParameter;
                }
                else if (parameterType == typeof(IServiceProvider))
                {
                    arguments[i] = providerParameter;
                }
                else
                {
                    FromKeyedServicesAttribute? keyedAttribute =
                        parameter.GetCustomAttribute<FromKeyedServicesAttribute>(inherit: false);
                    object? serviceKey = keyedAttribute?.Key;
                    bool hasDefaultValue = parameter.HasDefaultValue;
                    object? defaultValue = hasDefaultValue ? parameter.DefaultValue : null;

                    // ResolveService(provider, parameterType, serviceKey, hasDefaultValue, defaultValue)
                    Expression resolveCall = Expression.Call(
                        ResolveServiceMethod,
                        providerParameter,
                        Expression.Constant(parameterType, typeof(Type)),
                        ToObjectExpression(serviceKey),
                        Expression.Constant(hasDefaultValue, typeof(bool)),
                        ToObjectExpression(defaultValue));

                    arguments[i] = Expression.Convert(resolveCall, parameterType);
                }
            }

            NewExpression newExpression = Expression.New(constructor, arguments);
            return Expression.Lambda<Func<IServiceProvider, DapperContextOptions, TDapperContext>>(
                newExpression,
                providerParameter,
                optionsParameter).Compile();
        }

        private static Expression ToObjectExpression(object? value)
        {
            if (value is null)
            {
                return Expression.Constant(null, typeof(object));
            }

            Expression constant = Expression.Constant(value);
            return constant.Type == typeof(object) ? constant : Expression.Convert(constant, typeof(object));
        }

        private static object? ResolveService(
            IServiceProvider provider,
            Type serviceType,
            object? serviceKey,
            bool hasDefaultValue,
            object? defaultValue)
        {
            object? value = serviceKey is not null
                ? provider.GetKeyedService(serviceType, serviceKey)
                : provider.GetService(serviceType);

            if (value is not null)
            {
                return value;
            }

            if (hasDefaultValue)
            {
                return defaultValue;
            }

            throw new InvalidOperationException(
                serviceKey is not null
                    ? $"Unable to resolve keyed service for type '{serviceType}' (key '{serviceKey}') while attempting to activate '{ContextTypeName}'."
                    : $"Unable to resolve service for type '{serviceType}' while attempting to activate '{ContextTypeName}'.");
        }
    }
}
