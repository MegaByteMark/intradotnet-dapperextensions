using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class UnconstructableDapperContext : DapperContext, ISecondTestDbDapperContext
{
    public UnconstructableDapperContext(string connectionString) : base(new DapperContextOptions(connectionString))
    {
    }

    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
