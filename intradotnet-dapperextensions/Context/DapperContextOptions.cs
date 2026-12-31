using System;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// This class represents the options for configuring a Dapper context.
    /// It contains properties for the connection string and other options.
    /// </summary>
    public class DapperContextOptions
    {
        /// <summary>
        /// Gets or sets the connection string for the Dapper context.
        /// </summary>
        public string ConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// The constructor initializes the Dapper context options with defaults.
        /// It creates a new instance of DapperContextOptions.
        /// </summary>
        public DapperContextOptions()
        {
        }


        /// <summary>
        /// The constructor initializes the Dapper context options with the provided connection string.
        /// It throws an ArgumentNullException if the connection string is null.
        /// </summary>
        /// <param name="connectionString">The target connection string.</param>
        /// <exception cref="ArgumentNullException">Thrown when the connection string is null.</exception>
        public DapperContextOptions(string connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            ConnectionString = connectionString;
        }
    }
}