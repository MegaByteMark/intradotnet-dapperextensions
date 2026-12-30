using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class OptionsOnlyDapperContext : DapperContext, ITestDbDapperContext
{
    public OptionsOnlyDapperContext(DapperContextOptions options) : base(options)
    {
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
