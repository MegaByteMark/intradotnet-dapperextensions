using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class DuplicateDependencyConstructorDapperContext : DapperContext, ITestDbDapperContext
{
    public ITestDependency First { get; }

    public ITestDependency Second { get; }

    public DuplicateDependencyConstructorDapperContext(
        DapperContextOptions options,
        ITestDependency first,
        ITestDependency second) : base(options)
    {
        First = first;
        Second = second;
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
