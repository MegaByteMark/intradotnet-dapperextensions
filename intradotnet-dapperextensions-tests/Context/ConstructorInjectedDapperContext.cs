using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class ConstructorInjectedDapperContext : DapperContext, ITestDbDapperContext
{
    public bool ConstructedWithOptions { get; }

    public string? ConnectionStringSeenInConstructor { get; }

    public ConstructorInjectedDapperContext()
    {
        ConstructedWithOptions = false;
    }

    public ConstructorInjectedDapperContext(DapperContextOptions options) : base(options)
    {
        ConstructedWithOptions = true;
        ConnectionStringSeenInConstructor = options.ConnectionString;
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
