using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class KeyedDefaultConstructorDapperContext : DapperContext, ITestDbDapperContext
{
    public ITestDependency? Dependency { get; }

    public KeyedDefaultConstructorDapperContext(
        DapperContextOptions options,
        [FromKeyedServices("missing")] ITestDependency? dependency = null) : base(options)
    {
        Dependency = dependency;
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
