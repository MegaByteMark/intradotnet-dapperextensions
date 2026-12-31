# IntraDotNet.DapperExtensions
Utility library for Dapper to improve the development experience of common Dapper scenarios.

## Supported Frameworks

Version 3.0.0 targets:

- `net10.0` (.NET 10)
- `net11.0` (.NET 11)

> **Breaking change in 2.0.0:** `netstandard2.0` support has been removed. Consumers targeting older frameworks should remain on the 1.x release line.

> **Breaking change in 3.0.0:** Options validation now throws `OptionsValidationException` instead of `ArgumentException` when a connection string is not configured. Validation also runs at host startup via `ValidateOnStart`.

## Initializing a Dependency Injectable Context Wrapper for Dapper

First create a context class that inherits from `DapperContext` and implement `GetDbConnection`. The following example uses SQL Server via `Microsoft.Data.SqlClient`, but you can use any database provider that implements the .NET Data Provider schema. See [.NET Data Providers](https://learn.microsoft.com/en-us/dotnet/framework/data/adonet/data-providers).

```csharp
using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using Microsoft.Data.SqlClient;

namespace TestApp;

public interface ILocalSqlDapperContext : IDapperContext
{
}

/// <summary>
/// Creates a local SQL Server Dapper context using the connection string
/// provided in DapperContextOptions.
/// </summary>
public class LocalSqlDapperContext : DapperContext, ILocalSqlDapperContext
{
    public LocalSqlDapperContext() : base()
    {
    }

    public LocalSqlDapperContext(DapperContextOptions options) : base(options)
    {
    }

    public override DbConnection GetDbConnection()
    {
        return new SqlConnection(Options.ConnectionString);
    }
}
```

When the context is resolved from dependency injection, the library prefers a public constructor that accepts `DapperContextOptions` (optionally alongside other services resolved from dependency injection) and passes the configured options at construction time. A constructor that accepts `DapperContextOptions` should pass it to the base constructor (`: base(options)`) so `Options` is initialized. Contexts that only have a public parameterless constructor continue to work; the library creates them and applies the options via `Configure`. If a context has multiple public constructors accepting `DapperContextOptions`, mark the preferred one with `[ActivatorUtilitiesConstructor]`; otherwise the constructor with the most parameters is used. If tied, resolution throws `InvalidOperationException`. If the richest constructor's dependencies are not registered, resolution fails; mark a simpler constructor with `[ActivatorUtilitiesConstructor]` or register the dependencies. Context activation inspects constructors via reflection and compiles a delegate, so NativeAOT/trimming scenarios should preserve the context types' public constructors.

## Registering the Dapper Context in Dependency Injection

You can register your Dapper context in several ways. All registration overloads register the context as a **scoped** service.

| Overload | Options behavior |
| --- | --- |
| `AddDapperContext<TDapperContext>(Action<DapperContextOptions>)` | Configures named options for the implementation type; no fallback to default options. |
| `AddDapperContext<TDapperContext>()` | Reads named options for the implementation type, falling back to default/unnamed options when no connection string is configured. |
| `AddDapperContext<TIDapperContext, TDapperContext>(Action<DapperContextOptions>)` | Registers under the interface and configures named options for the implementation type; no fallback to default options. |
| `AddDapperContext<TIDapperContext, TDapperContext>()` | Registers under the interface and reads named options for the implementation type, falling back to default/unnamed options. |
| `AddDapperContext<TIDapperContext, TDapperContext>(string optionsName, Action<DapperContextOptions>)` | Registers under the interface and configures named options under the explicit name; no fallback to default options. |
| `AddDapperContext<TIDapperContext, TDapperContext>(string optionsName)` | Registers under the interface and reads named options under the explicit name, falling back to default/unnamed options. |

### Startup validation

When the application uses a host (for example `WebApplication` or the Generic Host), registered contexts are validated at host startup via `ValidateOnStart`. Each registration's effective options are checked (named options first, falling back to default/unnamed options for the no-configure overloads), so a missing connection string fails at startup instead of on the first request. Non-host scenarios (for example a plain `ServiceCollection` in tests) still validate when the context is resolved. Both paths throw `OptionsValidationException` when a connection string is not configured.

### 1. Using a configuration action (like EF Core)

```csharp
internal class Program
{
    private static void Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

        builder.Services.AddDapperContext<ILocalSqlDapperContext, LocalSqlDapperContext>(options =>
        {
            options.ConnectionString = builder.Configuration.GetConnectionString("LocalSql");
        });

        builder.Services.AddHostedService<Worker>();

        IHost host = builder.Build();
        host.Run();
    }
}
```

If you do not need an interface, you can register the concrete type directly:

```csharp
builder.Services.AddDapperContext<LocalSqlDapperContext>(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("LocalSql");
});
```

When you register through an interface, only the interface is registered (matching standard Microsoft DI behaviour). If you also need to resolve the concrete type, add a forwarding registration:

```csharp
builder.Services.AddDapperContext<ILocalSqlDapperContext, LocalSqlDapperContext>(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("LocalSql");
});

builder.Services.AddScoped<LocalSqlDapperContext>(sp =>
    (LocalSqlDapperContext)sp.GetRequiredService<ILocalSqlDapperContext>());
```

The configure-action overload registers named options keyed by the implementation type. This allows multiple contexts to have different connection strings:

```csharp
builder.Services.AddDapperContext<IFirstDbDapperContext, FirstDbDapperContext>(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("FirstDb");
});

builder.Services.AddDapperContext<ISecondDbDapperContext, SecondDbDapperContext>(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("SecondDb");
});
```

### 2. Using appsettings.json and the IOptions pattern

Add your connection string to `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "LocalSql": "your_connection_string"
  },
  "DapperContextOptions": {
    "ConnectionString": "your_connection_string"
  }
}
```

Then bind `DapperContextOptions` and register the context without a configure action:

```csharp
internal class Program
{
    private static void Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

        // Bind the default/unnamed DapperContextOptions from configuration
        builder.Services.Configure<DapperContextOptions>(
            builder.Configuration.GetSection("DapperContextOptions"));

        // Register context using IOptions
        builder.Services.AddDapperContext<ILocalSqlDapperContext, LocalSqlDapperContext>();

        builder.Services.AddHostedService<Worker>();

        IHost host = builder.Build();
        host.Run();
    }
}
```

When no named options are configured for a context, the library falls back to the default/unnamed `DapperContextOptions`. Named options configured through the configure-action overload take precedence.

If you do not need an interface, the single-generic no-configure overload is also available:

```csharp
builder.Services.Configure<DapperContextOptions>(
    builder.Configuration.GetSection("DapperContextOptions"));

builder.Services.AddDapperContext<LocalSqlDapperContext>();
```

### 3. Manually configuring named options (advanced)

Named options are keyed by the context implementation type's full name (`typeof(TDapperContext).FullName`, falling back to `Type.Name`). This is useful when you want to bind a named options section from configuration or share setup logic while still registering the context without a configure action:

```csharp
string optionsName = typeof(LocalSqlDapperContext).FullName
    ?? typeof(LocalSqlDapperContext).Name;

builder.Services.Configure<DapperContextOptions>(optionsName, options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("LocalSql");
});

builder.Services.AddDapperContext<ILocalSqlDapperContext, LocalSqlDapperContext>();
```

The configure-action overloads are simpler for most cases; manual named options are mainly useful for advanced configuration scenarios.

### 4. Registering the same implementation under multiple interfaces

If the same context implementation is registered under more than one interface, pass an explicit options name to each registration so each interface resolves its own options:

```csharp
builder.Services.AddDapperContext<IReadDbDapperContext, SqlDapperContext>(
    "ReadDb",
    options => options.ConnectionString = builder.Configuration.GetConnectionString("ReadDb"));

builder.Services.AddDapperContext<IWriteDbDapperContext, SqlDapperContext>(
    "WriteDb",
    options => options.ConnectionString = builder.Configuration.GetConnectionString("WriteDb"));
```

Without an explicit options name, options are keyed by the implementation type, so both registrations would share (and overwrite) the same options.

You can also configure the named options manually and register the context without a configure action:

```csharp
builder.Services.Configure<DapperContextOptions>("ReadDb", options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("ReadDb");
});

builder.Services.AddDapperContext<IReadDbDapperContext, SqlDapperContext>("ReadDb");
```

## Injecting and Using the Dapper Context

Contexts are registered as **scoped** services. Do not inject a scoped context directly into a singleton hosted service; instead, create a scope from `IServiceScopeFactory` when you need the context:

```csharp
using System.Data.Common;
using Dapper;
using IntraDotNet.DapperExtensions.Context;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TestApp;

public sealed class Worker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public Worker(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        ILocalSqlDapperContext context =
            scope.ServiceProvider.GetRequiredService<ILocalSqlDapperContext>();

        using DbConnection connection = context.GetDbConnection();
        var id = await connection.QuerySingleAsync<int>("SELECT 1 AS Id");
    }
}
```

**IMPORTANT**: `DbConnection` implements `IDisposable` and `IAsyncDisposable`. Always dispose connections with `using` or `await using` so the underlying connection resources are released promptly. Dapper opens a closed connection automatically when executing a query.

## Contributing

Contributions are welcome! Please see [CONTRIBUTING.md](CONTRIBUTING.md) for build, test, and release instructions.

## License

This project is licensed under the MIT License.
