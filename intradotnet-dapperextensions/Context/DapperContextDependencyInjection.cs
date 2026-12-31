using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// This class provides extension methods for registering a Dapper context with dependency injection.
    /// It allows you to configure the Dapper context options and register it with the service collection.
    /// </summary>
    /// <remarks>
    /// This class is used to register a Dapper context with dependency injection.
    /// It provides a method to configure the Dapper context options and register it with the service collection.
    /// <para>
    /// When the application uses a host (for example WebApplication or Generic Host), registered contexts are
    /// validated at host startup via <c>ValidateOnStart</c> so missing connection strings fail fast. Resolution-time
    /// validation remains in place as a backstop in all scenarios. Both paths throw <see cref="OptionsValidationException"/>
    /// when a connection string is not configured.
    /// </para>
    /// <para>
    /// Contexts are created through a public constructor accepting <see cref="DapperContextOptions"/> when one exists;
    /// otherwise a public parameterless constructor is used and options are applied via <see cref="DapperContext.Configure"/>.
    /// When multiple constructors accept <see cref="DapperContextOptions"/>, the constructor marked with
    /// <c>ActivatorUtilitiesConstructorAttribute</c> is preferred; otherwise the constructor with the most parameters is used.
    /// Resolution throws <see cref="InvalidOperationException"/> when the context type is abstract or an interface, has no
    /// usable constructor, or has ambiguous constructors.
    /// </para>
    /// </remarks>
    public static class DapperContextDependencyInjection
    {
        /// <summary>
        /// Registers a Dapper context with dependency injection without an explicit configuration action.
        /// </summary>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured, either at host startup (when using a host) or when the context is resolved.</exception>
        /// <remarks>
        /// The context is registered as a scoped service. Options are read from named options for
        /// <typeparamref name="TDapperContext"/>; when the named connection string is empty or whitespace, the
        /// default/unnamed <see cref="DapperContextOptions"/> are used as a fallback.
        /// <para>
        /// The context is created through a public constructor accepting <see cref="DapperContextOptions"/>
        /// (optionally alongside other services resolved from dependency injection) when one exists;
        /// otherwise a public parameterless constructor is used and options are applied via
        /// <see cref="DapperContext.Configure"/>.
        /// </para>
        /// </remarks>
        public static IServiceCollection AddDapperContext<TDapperContext>(
            this IServiceCollection services)
            where TDapperContext : class, IDapperContext
        {
            return services.AddDapperContext<TDapperContext, TDapperContext>();
        }

        /// <summary>
        /// Registers a Dapper context with dependency injection using the supplied configuration action.
        /// </summary>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <param name="configureOptions">The action to configure the Dapper context options.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="configureOptions"/> is null.</exception>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured, either at host startup (when using a host) or when the context is resolved.</exception>
        /// <remarks>
        /// The context is registered as a scoped service. The configuration action configures named options
        /// keyed by <typeparamref name="TDapperContext"/>; no fallback to default/unnamed options is performed.
        /// <para>
        /// The context is created through a public constructor accepting <see cref="DapperContextOptions"/>
        /// (optionally alongside other services resolved from dependency injection) when one exists;
        /// otherwise a public parameterless constructor is used and options are applied via
        /// <see cref="DapperContext.Configure"/>.
        /// </para>
        /// </remarks>
        public static IServiceCollection AddDapperContext<TDapperContext>(
            this IServiceCollection services,
            Action<DapperContextOptions> configureOptions)
            where TDapperContext : class, IDapperContext
        {
            return services.AddDapperContext<TDapperContext, TDapperContext>(configureOptions);
        }

        /// <summary>
        /// Registers an interface-backed Dapper context with dependency injection using the supplied configuration action.
        /// </summary>
        /// <typeparam name="TIDapperContext">The type of the Dapper context interface to register.</typeparam>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <param name="configureOptions">The action to configure the Dapper context options.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="configureOptions"/> is null.</exception>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured, either at host startup (when using a host) or when the context is resolved.</exception>
        /// <remarks>
        /// The context is registered as a scoped service under <typeparamref name="TIDapperContext"/>.
        /// The configuration action configures named options keyed by <typeparamref name="TDapperContext"/>;
        /// no fallback to default/unnamed options is performed.
        /// <para>
        /// The context is created through a public constructor accepting <see cref="DapperContextOptions"/>
        /// (optionally alongside other services resolved from dependency injection) when one exists;
        /// otherwise a public parameterless constructor is used and options are applied via
        /// <see cref="DapperContext.Configure"/>.
        /// </para>
        /// </remarks>
        public static IServiceCollection AddDapperContext<TIDapperContext, TDapperContext>(
            this IServiceCollection services,
            Action<DapperContextOptions> configureOptions)
            where TDapperContext : class, IDapperContext, TIDapperContext
            where TIDapperContext : class, IDapperContext
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configureOptions);

            string optionsName = GetOptionsKey<TDapperContext>();
            services.Configure(optionsName, configureOptions);

            return AddDapperContextInternal<TIDapperContext, TDapperContext>(services, allowDefaultFallback: false);
        }

        /// <summary>
        /// Registers an interface-backed Dapper context with dependency injection using an explicit options name
        /// and the supplied configuration action.
        /// </summary>
        /// <typeparam name="TIDapperContext">The type of the Dapper context interface to register.</typeparam>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <param name="optionsName">The name of the <see cref="DapperContextOptions"/> instance to configure and resolve.</param>
        /// <param name="configureOptions">The action to configure the Dapper context options.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/>, <paramref name="optionsName"/>, or <paramref name="configureOptions"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="optionsName"/> is empty or whitespace.</exception>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured, either at host startup (when using a host) or when the context is resolved.</exception>
        /// <remarks>
        /// The context is registered as a scoped service under <typeparamref name="TIDapperContext"/>.
        /// The configuration action configures named options under <paramref name="optionsName"/>; no fallback to
        /// default/unnamed options is performed. Use this overload when the same implementation type is registered
        /// under multiple interfaces and each registration needs its own options.
        /// <para>
        /// The context is created through a public constructor accepting <see cref="DapperContextOptions"/>
        /// (optionally alongside other services resolved from dependency injection) when one exists;
        /// otherwise a public parameterless constructor is used and options are applied via
        /// <see cref="DapperContext.Configure"/>.
        /// </para>
        /// </remarks>
        public static IServiceCollection AddDapperContext<TIDapperContext, TDapperContext>(
            this IServiceCollection services,
            string optionsName,
            Action<DapperContextOptions> configureOptions)
            where TDapperContext : class, IDapperContext, TIDapperContext
            where TIDapperContext : class, IDapperContext
        {
            ArgumentNullException.ThrowIfNull(services);
            ValidateOptionsName(optionsName);
            ArgumentNullException.ThrowIfNull(configureOptions);

            services.Configure(optionsName, configureOptions);

            return AddDapperContextInternal<TIDapperContext, TDapperContext>(
                services,
                allowDefaultFallback: false,
                optionsName: optionsName);
        }

        /// <summary>
        /// Registers an interface-backed Dapper context with dependency injection without an explicit configuration action.
        /// </summary>
        /// <typeparam name="TIDapperContext">The type of the Dapper context interface to register.</typeparam>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured, either at host startup (when using a host) or when the context is resolved.</exception>
        /// <remarks>
        /// The context is registered as a scoped service under <typeparamref name="TIDapperContext"/>.
        /// Options are read from named options for <typeparamref name="TDapperContext"/>; when the named
        /// connection string is empty, the default/unnamed <see cref="DapperContextOptions"/> are used as a fallback.
        /// <para>
        /// The context is created through a public constructor accepting <see cref="DapperContextOptions"/>
        /// (optionally alongside other services resolved from dependency injection) when one exists;
        /// otherwise a public parameterless constructor is used and options are applied via
        /// <see cref="DapperContext.Configure"/>.
        /// </para>
        /// </remarks>
        public static IServiceCollection AddDapperContext<TIDapperContext, TDapperContext>(
            this IServiceCollection services)
            where TDapperContext : class, IDapperContext, TIDapperContext
            where TIDapperContext : class, IDapperContext
        {
            ArgumentNullException.ThrowIfNull(services);

            return AddDapperContextInternal<TIDapperContext, TDapperContext>(services);
        }

        /// <summary>
        /// Registers an interface-backed Dapper context with dependency injection using an explicit options name.
        /// </summary>
        /// <typeparam name="TIDapperContext">The type of the Dapper context interface to register.</typeparam>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <param name="optionsName">The name of the <see cref="DapperContextOptions"/> instance to resolve.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="optionsName"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="optionsName"/> is empty or whitespace.</exception>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured, either at host startup (when using a host) or when the context is resolved.</exception>
        /// <remarks>
        /// The context is registered as a scoped service under <typeparamref name="TIDapperContext"/>.
        /// Options are read from named options under <paramref name="optionsName"/>; when the named connection string is empty or whitespace,
        /// the default/unnamed <see cref="DapperContextOptions"/> are used as a fallback. Use this overload when the same
        /// implementation type is registered under multiple interfaces and each registration needs its own options.
        /// <para>
        /// The context is created through a public constructor accepting <see cref="DapperContextOptions"/>
        /// (optionally alongside other services resolved from dependency injection) when one exists;
        /// otherwise a public parameterless constructor is used and options are applied via
        /// <see cref="DapperContext.Configure"/>.
        /// </para>
        /// </remarks>
        public static IServiceCollection AddDapperContext<TIDapperContext, TDapperContext>(
            this IServiceCollection services,
            string optionsName)
            where TDapperContext : class, IDapperContext, TIDapperContext
            where TIDapperContext : class, IDapperContext
        {
            ArgumentNullException.ThrowIfNull(services);
            ValidateOptionsName(optionsName);

            return AddDapperContextInternal<TIDapperContext, TDapperContext>(services, optionsName: optionsName);
        }

        /// <summary>
        /// Registers the context implementation and resolves its options when the context is created.
        /// </summary>
        /// <typeparam name="TIDapperContext">The type of the Dapper context interface to register.</typeparam>
        /// <typeparam name="TDapperContext">The type of the Dapper context to register.</typeparam>
        /// <param name="services">The service collection to register the Dapper context with.</param>
        /// <param name="allowDefaultFallback">Whether to fall back to default/unnamed options when named options have no connection string.</param>
        /// <param name="optionsName">An explicit options name to resolve; when null, options are keyed by <typeparamref name="TDapperContext"/>.</param>
        /// <returns>The service collection with the Dapper context registered.</returns>
        private static IServiceCollection AddDapperContextInternal<TIDapperContext, TDapperContext>(
            IServiceCollection services,
            bool allowDefaultFallback = true,
            string? optionsName = null)
            where TDapperContext : class, IDapperContext, TIDapperContext
            where TIDapperContext : class, IDapperContext
        {
            // Resolve the options name once at registration time: an explicit name takes
            // precedence over the implementation type key.
            string resolvedOptionsName = optionsName ?? GetOptionsKey<TDapperContext>();

            // Record this registration for startup validation. The validator checks the effective
            // options (named options, falling back to default options when allowed) when the host
            // starts, so misconfiguration fails fast instead of on first resolution. Resolution-time
            // validation below remains as a backstop in all scenarios.
            services.AddOptions<DapperContextStartupValidationOptions>()
                .Configure(options => options.Registrations.Add(
                    new DapperContextRegistration(resolvedOptionsName, typeof(TDapperContext), allowDefaultFallback)));

            // Register the startup validator and ValidateOnStart once per service collection,
            // regardless of how many contexts are registered.
            if (!services.Any(descriptor =>
                    descriptor.ServiceType == typeof(IValidateOptions<DapperContextStartupValidationOptions>)))
            {
                services.TryAddEnumerable(
                    ServiceDescriptor.Singleton<IValidateOptions<DapperContextStartupValidationOptions>, DapperContextStartupValidator>());
                services.AddOptions<DapperContextStartupValidationOptions>().ValidateOnStart();
            }

            services.AddScoped<TIDapperContext, TDapperContext>(provider =>
            {
                // Retrieve the Dapper context options from the service provider.
                // This assumes that the options have been configured previously.
                // If the options are not configured, an exception will be thrown.
                var optionsSnapshot = provider.GetRequiredService<IOptionsSnapshot<DapperContextOptions>>();
                DapperContextOptions options = optionsSnapshot.Get(resolvedOptionsName);

                if (!DapperContextValidation.HasConnectionString(options) && allowDefaultFallback)
                {
                    options = optionsSnapshot.Value;
                }

                ValidateOptions(options, resolvedOptionsName, typeof(TDapperContext), allowDefaultFallback);

                // Create the context through the cached activator. Contexts with a constructor
                // accepting DapperContextOptions receive the options at construction time;
                // older contexts with only a parameterless constructor are still supported.
                TDapperContext context = ContextActivator<TDapperContext>.Create(provider, options);

                return context;
            });

            return services;
        }

        /// <summary>
        /// Validates the Dapper context options to ensure that the connection string is configured.
        /// It throws an <see cref="OptionsValidationException"/> if the connection string is not configured.
        /// </summary>
        /// <param name="options">The Dapper context options to validate.</param>
        /// <param name="optionsName">The options name used by the registration.</param>
        /// <param name="contextType">The context implementation type.</param>
        /// <param name="allowDefaultFallback">Whether the registration falls back to default/unnamed options.</param>
        /// <exception cref="OptionsValidationException">Thrown when the connection string is not configured.</exception>
        /// <remarks>
        /// This method is used to validate the Dapper context options.
        /// It ensures that the connection string is configured before creating a Dapper context.
        /// </remarks>
        private static void ValidateOptions(
            DapperContextOptions options,
            string optionsName,
            Type contextType,
            bool allowDefaultFallback)
        {
            if (!DapperContextValidation.HasConnectionString(options))
            {
                throw new OptionsValidationException(
                    optionsName,
                    typeof(DapperContextOptions),
                    new[]
                    {
                        DapperContextValidation.GetMissingConnectionStringMessage(optionsName, contextType, allowDefaultFallback)
                    });
            }
        }

        /// <summary>
        /// Validates an explicitly supplied options name.
        /// </summary>
        /// <param name="optionsName">The options name to validate.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="optionsName"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="optionsName"/> is empty or whitespace.</exception>
        private static void ValidateOptionsName(string optionsName)
        {
            ArgumentNullException.ThrowIfNull(optionsName);

            if (string.IsNullOrWhiteSpace(optionsName))
                throw new ArgumentException("Options name cannot be empty or whitespace.", nameof(optionsName));
        }

        /// <summary>
        /// This method returns the Dapper context options key name to ensure that the correct DapperContextOptions is extracted from the DI container.
        /// </summary>
        /// <returns>The registered type name for TDapperContext.</returns>
        private static string GetOptionsKey<TDapperContext>()
        where TDapperContext : class, IDapperContext
        {
            return typeof(TDapperContext).FullName ?? typeof(TDapperContext).Name;
        }
    }
}
