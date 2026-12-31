using System;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Shared validation helpers for Dapper context options.
    /// </summary>
    internal static class DapperContextValidation
    {
        /// <summary>
        /// Builds the failure message used when a Dapper context has no connection string configured.
        /// </summary>
        /// <param name="optionsName">The options name used by the registration.</param>
        /// <param name="contextType">The context implementation type.</param>
        /// <returns>The failure message.</returns>
        public static string GetMissingConnectionStringMessage(string optionsName, Type contextType)
        {
            return $"Connection string is not configured for Dapper context '{contextType.FullName}' " +
                   $"(options name '{optionsName}').";
        }
    }
}
