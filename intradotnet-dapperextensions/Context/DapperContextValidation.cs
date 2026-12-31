using System;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Shared validation helpers for Dapper context options.
    /// </summary>
    internal static class DapperContextValidation
    {
        /// <summary>
        /// Returns whether the options have a non-empty connection string.
        /// </summary>
        /// <param name="options">The options to check.</param>
        /// <returns><see langword="true"/> when a connection string is configured; otherwise <see langword="false"/>.</returns>
        public static bool HasConnectionString(DapperContextOptions options)
        {
            return !string.IsNullOrWhiteSpace(options.ConnectionString);
        }

        /// <summary>
        /// Builds the failure message used when a Dapper context has no connection string configured.
        /// </summary>
        /// <param name="optionsName">The options name used by the registration.</param>
        /// <param name="contextType">The context implementation type.</param>
        /// <param name="allowDefaultFallback">Whether the registration falls back to default/unnamed options.</param>
        /// <returns>The failure message.</returns>
        public static string GetMissingConnectionStringMessage(
            string optionsName,
            Type contextType,
            bool allowDefaultFallback)
        {
            string contextTypeName = contextType.FullName ?? contextType.Name;
            string optionsSource = allowDefaultFallback
                ? $"options name '{optionsName}' or default options"
                : $"options name '{optionsName}'";

            return $"Connection string is not configured for Dapper context '{contextTypeName}' ({optionsSource}).";
        }
    }
}
