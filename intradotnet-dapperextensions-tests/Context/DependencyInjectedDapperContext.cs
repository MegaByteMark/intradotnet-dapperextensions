using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class DependencyInjectedDapperContext : DapperContext, ISecondTestDbDapperContext
{
    public bool ConstructedWithOptions { get; }

    public ITestDependency? Dependency { get; }

    public DependencyInjectedDapperContext()
    {
        ConstructedWithOptions = false;
    }

    public DependencyInjectedDapperContext(DapperContextOptions options, ITestDependency dependency) : base(options)
    {
        ConstructedWithOptions = true;
        Dependency = dependency;
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
