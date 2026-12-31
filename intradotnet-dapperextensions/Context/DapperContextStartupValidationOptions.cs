using System.Collections.Generic;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// Collects Dapper context registrations so they can be validated during host startup.
    /// </summary>
    internal sealed class DapperContextStartupValidationOptions
    {
        /// <summary>
        /// The registrations to validate at startup.
        /// </summary>
        public List<DapperContextRegistration> Registrations { get; } = new();
    }
}
