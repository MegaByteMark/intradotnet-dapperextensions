using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;

namespace IntraDotNet.DapperExtensions.Tests.Context;

public class SecondTestDbDapperContext : DapperContext, ISecondTestDbDapperContext
{
    public override DbConnection GetDbConnection()
    {
        return new FakeDbConnection(Options.ConnectionString);
    }
}
