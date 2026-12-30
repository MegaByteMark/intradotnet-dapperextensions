using System;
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
            bool hasOptionsConstructor = typeof(TDapperContext).GetConstructors()
                .Any(constructor => constructor.GetParameters()
                    .Any(parameter => parameter.ParameterType == typeof(DapperContextOptions)));

            if (hasOptionsConstructor)
            {
                // CreateFactory inspects the constructors once and returns a delegate that passes
                // our options argument and resolves any remaining constructor parameters from the
                // service provider (for example ILogger<MyDapperContext>).
                ObjectFactory factory = ActivatorUtilities.CreateFactory(
                    typeof(TDapperContext),
                    new[] { typeof(DapperContextOptions) });

                return (provider, options) =>
                    (TDapperContext)factory(provider, new object[] { options });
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
    }
}