using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Creates <typeparamref name="TDapperContext"/> instances using the best available constructor.
    /// </summary>
    /// <typeparam name="TDapperContext">The type of the Dapper context to create.</typeparam>
    /// <remarks>
    /// The factory delegate is built once per closed <typeparamref name="TDapperContext"/> type and
    /// cached in a static field. Reflection is only used during that one-time initialization;
    /// resolving a context afterwards is a plain delegate call.
    /// <para>
    /// When multiple public constructors accept <see cref="DapperContextOptions"/>, the constructor marked
    /// with <see cref="ActivatorUtilitiesConstructorAttribute"/> is preferred; otherwise the constructor with
    /// the most parameters is used. If multiple constructors have the same number of parameters, resolution
    /// throws an <see cref="InvalidOperationException"/> asking the consumer to mark the preferred constructor.
    /// </para>
    /// </remarks>
    internal static class ContextActivator<TDapperContext>
        where TDapperContext : class, IDapperContext
    {
        // A static field on a generic type is initialized once per closed type, and the CLR
        // guarantees thread-safe initialization. The constructor inspection and factory
        // creation below therefore happen only once for each context type.
        private static readonly Func<IServiceProvider, DapperContextOptions, TDapperContext> Factory =
            CreateFactory();

        /// <summary>
        /// Creates a context instance using the cached factory.
        /// </summary>
        /// <param name="provider">The service provider used to resolve constructor dependencies.</param>
        /// <param name="options">The validated options for the context.</param>
        /// <returns>The created context.</returns>
        public static TDapperContext Create(IServiceProvider provider, DapperContextOptions options)
            => Factory(provider, options);

        private static Func<IServiceProvider, DapperContextOptions, TDapperContext> CreateFactory()
        {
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
                $"Could not create Dapper context '{typeof(TDapperContext).FullName}'. " +
                $"Add a public constructor accepting {nameof(DapperContextOptions)} or a public parameterless constructor.");
        }

        private static ConstructorInfo? SelectConstructor(
            List<ConstructorInfo> optionsConstructors,
            out string? error)
        {
            error = null;

            // Honor [ActivatorUtilitiesConstructor] first, matching ActivatorUtilities behaviour.
            List<ConstructorInfo> preferredConstructors = optionsConstructors
                .Where(constructor => constructor.IsDefined(typeof(ActivatorUtilitiesConstructorAttribute), inherit: false))
                .ToList();

            if (preferredConstructors.Count == 1)
            {
                return preferredConstructors[0];
            }

            if (preferredConstructors.Count > 1)
            {
                error = $"Multiple constructors on Dapper context '{typeof(TDapperContext).FullName}' are marked with " +
                        $"[{nameof(ActivatorUtilitiesConstructorAttribute)}]. Mark only one constructor as preferred.";
                return null;
            }

            // Otherwise prefer the constructor with the most parameters (the richest injectable
            // constructor). ActivatorUtilities itself throws when multiple constructors accept the
            // provided arguments, so select one explicitly and disambiguate the factory below.
            int maxParameterCount = optionsConstructors.Max(constructor => constructor.GetParameters().Length);
            List<ConstructorInfo> richestConstructors = optionsConstructors
                .Where(constructor => constructor.GetParameters().Length == maxParameterCount)
                .ToList();

            if (richestConstructors.Count == 1)
            {
                return richestConstructors[0];
            }

            error = $"Multiple public constructors on Dapper context '{typeof(TDapperContext).FullName}' accept " +
                    $"{nameof(DapperContextOptions)} with the same number of parameters. " +
                    $"Mark the preferred constructor with [{nameof(ActivatorUtilitiesConstructorAttribute)}] " +
                    "or remove the ambiguity.";
            return null;
        }

        private static Func<IServiceProvider, DapperContextOptions, TDapperContext> CreateOptionsConstructorFactory(
            ConstructorInfo constructor)
        {
            ParameterInfo[] parameters = constructor.GetParameters();

            // Passing every parameter type of the selected constructor ensures ActivatorUtilities
            // selects that exact constructor. Passing only DapperContextOptions would match every
            // constructor that accepts options and trigger its ambiguity error.
            Type[] argumentTypes = parameters.Select(parameter => parameter.ParameterType).ToArray();

            ObjectFactory factory;
            try
            {
                factory = ActivatorUtilities.CreateFactory(typeof(TDapperContext), argumentTypes);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
                return (provider, options) => throw new InvalidOperationException(
                    $"Could not create Dapper context '{typeof(TDapperContext).FullName}': {exception.Message}",
                    exception);
            }

            return (provider, options) =>
            {
                object?[] arguments = new object?[parameters.Length];

                for (int i = 0; i < parameters.Length; i++)
                {
                    ParameterInfo parameter = parameters[i];
                    Type parameterType = parameter.ParameterType;

                    if (parameterType == typeof(DapperContextOptions))
                    {
                        arguments[i] = options;
                    }
                    else if (parameterType == typeof(IServiceProvider))
                    {
                        arguments[i] = provider;
                    }
                    else
                    {
                        arguments[i] = ResolveArgument(provider, parameter);
                    }
                }

                return (TDapperContext)factory(provider, arguments);
            };
        }

        private static object? ResolveArgument(IServiceProvider provider, ParameterInfo parameter)
        {
            Type parameterType = parameter.ParameterType;

            // Support [FromKeyedServices] the same way ActivatorUtilities does.
            FromKeyedServicesAttribute? keyedAttribute =
                parameter.GetCustomAttribute<FromKeyedServicesAttribute>(inherit: false);
            if (keyedAttribute is not null && keyedAttribute.Key is not null)
            {
                return provider.GetRequiredKeyedService(parameterType, keyedAttribute.Key);
            }

            object? value = provider.GetService(parameterType);
            if (value is not null)
            {
                return value;
            }

            if (parameter.HasDefaultValue)
            {
                return parameter.DefaultValue;
            }

            throw new InvalidOperationException(
                $"Unable to resolve service for type '{parameterType}' while attempting to activate " +
                $"'{typeof(TDapperContext).FullName}'.");
        }
    }
}
