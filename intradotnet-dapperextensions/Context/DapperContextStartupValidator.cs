using System.Collections.Generic;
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
    /// </remarks>
    internal sealed class DapperContextStartupValidator : IValidateOptions<DapperContextStartupValidationOptions>
    {
        private readonly IOptionsMonitor<DapperContextOptions> _optionsMonitor;

        public DapperContextStartupValidator(IOptionsMonitor<DapperContextOptions> optionsMonitor)
        {
            _optionsMonitor = optionsMonitor;
        }

        /// <summary>
        /// Validates all registered Dapper context options.
        /// </summary>
        /// <param name="name">The options name being validated (unused).</param>
        /// <param name="options">The collected registrations to validate.</param>
        /// <returns>The validation result.</returns>
        public ValidateOptionsResult Validate(string? name, DapperContextStartupValidationOptions options)
        {
            List<string>? failures = null;

            foreach (DapperContextRegistration registration in options.Registrations)
            {
                // Resolve the same effective options the DI factory would use: named options
                // first, falling back to the default/unnamed options when allowed.
                DapperContextOptions effectiveOptions = _optionsMonitor.Get(registration.OptionsName);

                if (string.IsNullOrEmpty(effectiveOptions.ConnectionString) && registration.AllowDefaultFallback)
                {
                    effectiveOptions = _optionsMonitor.Get(Options.DefaultName);
                }

                if (string.IsNullOrEmpty(effectiveOptions.ConnectionString))
                {
                    failures ??= new List<string>();
                    failures.Add(
                        $"Connection string is not configured for Dapper context '{registration.ContextType.FullName}' " +
                        $"(options name '{registration.OptionsName}').");
                }
            }

            return failures is null
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures);
        }
    }
}
