using System;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Describes a Dapper context registration for startup options validation.
    /// </summary>
    internal sealed class DapperContextRegistration
    {
        public DapperContextRegistration(string optionsName, Type contextType, bool allowDefaultFallback)
        {
            OptionsName = optionsName;
            ContextType = contextType;
            AllowDefaultFallback = allowDefaultFallback;
        }

        /// <summary>
        /// The name of the <see cref="DapperContextOptions"/> instance used by the registration.
        /// </summary>
        public string OptionsName { get; }

        /// <summary>
        /// The context implementation type, used in validation failure messages.
        /// </summary>
        public Type ContextType { get; }

        /// <summary>
        /// Whether the registration falls back to default/unnamed options when named options are empty.
        /// </summary>
        public bool AllowDefaultFallback { get; }
    }
}
