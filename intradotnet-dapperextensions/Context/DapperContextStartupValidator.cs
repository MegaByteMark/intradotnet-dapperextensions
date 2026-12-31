using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Validates the effective options of every registered Dapper context at host startup.
    /// </summary>
    /// <remarks>
    /// Validation runs on the effective options: named options first, then the default/unnamed
    /// options when the registration allows fallback. This mirrors the options resolution
    /// performed when a context is created, so valid configurations are not rejected at startup.
    /// A scope is created for validation so options configured with scoped dependencies can be
    /// resolved the same way as at resolution time.
    /// </remarks>
    internal sealed class DapperContextStartupValidator : IValidateOptions<DapperContextStartupValidationOptions>
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public DapperContextStartupValidator(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        /// <summary>
        /// Validates all registered Dapper context options.
        /// </summary>
        /// <param name="name">The options name being validated (unused).</param>
        /// <param name="options">The collected registrations to validate.</param>
        /// <returns>The validation result.</returns>
        public ValidateOptionsResult Validate(string? name, DapperContextStartupValidationOptions options)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            IOptionsSnapshot<DapperContextOptions> optionsSnapshot =
                scope.ServiceProvider.GetRequiredService<IOptionsSnapshot<DapperContextOptions>>();

            List<string>? failures = null;
            string? firstFailedOptionsName = null;

            foreach (DapperContextRegistration registration in options.Registrations)
            {
                // Resolve the same effective options the DI factory would use: named options
                // first, falling back to the default/unnamed options when allowed.
                DapperContextOptions effectiveOptions = optionsSnapshot.Get(registration.OptionsName);

                if (!DapperContextValidation.HasConnectionString(effectiveOptions) && registration.AllowDefaultFallback)
                {
                    effectiveOptions = optionsSnapshot.Value;
                }

                if (!DapperContextValidation.HasConnectionString(effectiveOptions))
                {
                    failures ??= new List<string>();
                    firstFailedOptionsName ??= registration.OptionsName;
                    failures.Add(DapperContextValidation.GetMissingConnectionStringMessage(
                        registration.OptionsName,
                        registration.ContextType,
                        registration.AllowDefaultFallback));
                }
            }

            if (failures is not null)
            {
                // Throw OptionsValidationException with the DapperContextOptions type and the first
                // failing registration's options name so startup and resolution-time exceptions match.
                throw new OptionsValidationException(
                    firstFailedOptionsName!,
                    typeof(DapperContextOptions),
                    failures);
            }

            return ValidateOptionsResult.Success;
        }
    }
}
