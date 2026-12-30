using System.Data.Common;

namespace IntraDotNet.DapperExtensions.Context
{
    /// <summary>
    /// This interface defines the contract for a Dapper context.
    /// It provides methods to configure the context and retrieve a database connection.
    /// </summary>
    public interface IDapperContext
    {
        /// <summary>
        /// This method configures the Dapper context with the provided options.
        /// It throws an ArgumentNullException if the options are null.
        /// This is used to set up the connection string and other settings.
        /// </summary>
        /// <param name="options">The options used to configure the Dapper context.</param>
        IDapperContext Configure(DapperContextOptions options);

        /// <summary>
        /// This method is used to get a database connection.
        /// It is an abstract method that must be implemented by derived classes.
        /// The derived class should provide the specific implementation for getting a database connection.
        /// </summary>
        /// <returns>A DbConnection object representing the database connection.</returns>
        /// <remarks>
        /// This method is used to get a database connection.
        /// The derived class should provide the specific implementation for getting a database connection.
        /// </remarks>
        DbConnection GetDbConnection();
    }
}