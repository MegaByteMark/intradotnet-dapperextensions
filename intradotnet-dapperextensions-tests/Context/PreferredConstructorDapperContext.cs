using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class PreferredConstructorDapperContext : DapperContext, ISecondTestDbDapperContext
{
    public bool UsedPreferredConstructor { get; }

    [ActivatorUtilitiesConstructor]
    public PreferredConstructorDapperContext(DapperContextOptions options) : base(options)
    {
        UsedPreferredConstructor = true;
    }

    public PreferredConstructorDapperContext(DapperContextOptions options, ITestDependency dependency) : base(options)
    {
        UsedPreferredConstructor = false;
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
