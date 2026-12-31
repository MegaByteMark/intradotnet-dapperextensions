using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class AmbiguousConstructorDapperContext : DapperContext, ITestDbDapperContext
{
    public AmbiguousConstructorDapperContext(DapperContextOptions options, ITestDependency dependency) : base(options)
    {
    }

    public AmbiguousConstructorDapperContext(DapperContextOptions options, int value) : base(options)
    {
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
