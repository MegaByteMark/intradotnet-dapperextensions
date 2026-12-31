using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class OverloadedConstructorDapperContext : DapperContext, ITestDbDapperContext
{
    public bool UsedOptionsAndDependencyConstructor { get; }

    public ITestDependency? Dependency { get; }

    public OverloadedConstructorDapperContext(DapperContextOptions options) : base(options)
    {
        UsedOptionsAndDependencyConstructor = false;
    }

    public OverloadedConstructorDapperContext(DapperContextOptions options, ITestDependency dependency) : base(options)
    {
        UsedOptionsAndDependencyConstructor = true;
        Dependency = dependency;
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
