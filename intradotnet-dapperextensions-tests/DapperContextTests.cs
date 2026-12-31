using System.Data.Common;
using IntraDotNet.DapperExtensions.Context;
using IntraDotNet.DapperExtensions.Tests.Context;
using IntraDotNet.DapperExtensions.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IntraDotNet.DapperExtensions.Tests;

public class DapperContextTests
{
    private const string FirstConnectionString = "Server=first;Database=first;";
    private const string SecondConnectionString = "Server=second;Database=second;";

    [Fact]
    public void ConfigureAction_RegistersContext_AndUsesConnectionString()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext context = scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        Assert.NotNull(context);

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void IOptions_UnnamedConfiguration_RegistersContext()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext context = scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        Assert.NotNull(context);

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void SingleGenericNoConfigure_UnnamedConfiguration_RegistersContext()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        TestDbDapperContext context = scope.ServiceProvider.GetRequiredService<TestDbDapperContext>();
        Assert.NotNull(context);

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void MultipleContexts_ConfigureAction_UsesSeparateConnectionStrings()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ISecondTestDbDapperContext, SecondTestDbDapperContext>(options =>
        {
            options.ConnectionString = SecondConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext firstContext = scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        ISecondTestDbDapperContext secondContext = scope.ServiceProvider.GetRequiredService<ISecondTestDbDapperContext>();

        using DbConnection firstConnection = firstContext.GetDbConnection();
        using DbConnection secondConnection = secondContext.GetDbConnection();

        Assert.Equal(FirstConnectionString, firstConnection.ConnectionString);
        Assert.Equal(SecondConnectionString, secondConnection.ConnectionString);
    }

    [Fact]
    public void ConfigureAction_EmptyConnectionString_DoesNotFallBackToDefault()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(_ => { });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.Equal(
            typeof(TestDbDapperContext).FullName ?? typeof(TestDbDapperContext).Name,
            exception.OptionsName);
        Assert.Equal(typeof(DapperContextOptions), exception.OptionsType);
        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(TestDbDapperContext).FullName!));
    }

    [Fact]
    public void NoConfiguration_ThrowsOptionsValidationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.Equal(
            typeof(TestDbDapperContext).FullName ?? typeof(TestDbDapperContext).Name,
            exception.OptionsName);
        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(TestDbDapperContext).FullName!));
    }

    [Fact]
    public void AddDapperContext_NullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DapperContextDependencyInjection.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(
                null!,
                _ => { }));
    }

    [Fact]
    public void AddDapperContext_NullConfigureOptions_ThrowsArgumentNullException()
    {
        IServiceCollection services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() =>
            services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(
                (Action<DapperContextOptions>)null!));
    }

    [Fact]
    public void Context_IsRegisteredAsScoped()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        Assert.Throws<InvalidOperationException>(() =>
            provider.GetRequiredService<ITestDbDapperContext>());

        using IServiceScope scope = provider.CreateScope();
        ITestDbDapperContext context = scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        Assert.NotNull(context);
    }

    [Fact]
    public void DapperContext_Configure_NullOptions_ThrowsArgumentNullException()
    {
        TestDbDapperContext context = new();

        Assert.Throws<ArgumentNullException>(() => context.Configure(null!));
    }

    [Fact]
    public void DapperContext_Configure_ReturnsSameInstance()
    {
        TestDbDapperContext context = new();
        DapperContextOptions options = new(FirstConnectionString);

        IDapperContext configured = context.Configure(options);

        Assert.Same(context, configured);
    }

    [Fact]
    public void DapperContextOptions_DefaultConnectionString_IsEmpty()
    {
        DapperContextOptions options = new();

        Assert.Equal(string.Empty, options.ConnectionString);
    }

    [Fact]
    public void DapperContextOptions_NullConnectionString_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new DapperContextOptions(null!));
    }

    [Fact]
    public void SingleConfigureGeneric_RegistersContext_AndUsesConnectionString()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<TestDbDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        TestDbDapperContext context = scope.ServiceProvider.GetRequiredService<TestDbDapperContext>();
        Assert.NotNull(context);

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void AddDapperContext_NoConfigure_NullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DapperContextDependencyInjection.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(null!));
    }

    [Fact]
    public void AddDapperContext_SingleGenericNoConfigure_NullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DapperContextDependencyInjection.AddDapperContext<TestDbDapperContext>(null!));
    }

    [Fact]
    public void NamedOptions_ManualConfiguration_TakesPrecedenceOverDefaultOptions()
    {
        IServiceCollection services = new ServiceCollection();
        string optionsName = typeof(TestDbDapperContext).FullName
            ?? typeof(TestDbDapperContext).Name;

        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = "default-connection-string";
        });
        services.Configure<DapperContextOptions>(optionsName, options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext context = scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void GetDbConnection_ReturnsNewConnectionEachCall()
    {
        TestDbDapperContext context = new(new DapperContextOptions(FirstConnectionString));

        using DbConnection first = context.GetDbConnection();
        using DbConnection second = context.GetDbConnection();

        Assert.NotSame(first, second);
        Assert.Equal(FirstConnectionString, first.ConnectionString);
        Assert.Equal(FirstConnectionString, second.ConnectionString);
    }

    [Fact]
    public void DapperContext_DefaultConstructor_InitializesDefaultOptions()
    {
        TestDbDapperContext context = new();

        using DbConnection connection = context.GetDbConnection();

        Assert.Equal(string.Empty, connection.ConnectionString);
    }

    [Fact]
    public void DapperContext_OptionsConstructor_ConfiguresOptions()
    {
        TestDbDapperContext context = new(new DapperContextOptions(FirstConnectionString));

        using DbConnection connection = context.GetDbConnection();

        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void ContextWithOptionsConstructor_UsesConstructorInjection()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, ConstructorInjectedDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ConstructorInjectedDapperContext context = Assert.IsType<ConstructorInjectedDapperContext>(
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.True(context.ConstructedWithOptions);
        Assert.Equal(FirstConnectionString, context.ConnectionStringSeenInConstructor);
    }

    [Fact]
    public void ContextWithOptionsConstructor_ResolvesAdditionalDependenciesFromDI()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddSingleton<ITestDependency, TestDependency>();
        services.AddDapperContext<ISecondTestDbDapperContext, DependencyInjectedDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        DependencyInjectedDapperContext context = Assert.IsType<DependencyInjectedDapperContext>(
            scope.ServiceProvider.GetRequiredService<ISecondTestDbDapperContext>());

        Assert.True(context.ConstructedWithOptions);
        Assert.IsType<TestDependency>(context.Dependency);

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void ContextWithParameterlessConstructorOnly_UsesConfigureFallback()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ISecondTestDbDapperContext, SecondTestDbDapperContext>(options =>
        {
            options.ConnectionString = SecondConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ISecondTestDbDapperContext context =
            scope.ServiceProvider.GetRequiredService<ISecondTestDbDapperContext>();

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(SecondConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void ContextWithOnlyOptionsConstructor_IsConstructedViaOptionsConstructor()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, OptionsOnlyDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        OptionsOnlyDapperContext context = Assert.IsType<OptionsOnlyDapperContext>(
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void ContextWithNoUsableConstructor_ThrowsHelpfulInvalidOperationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ISecondTestDbDapperContext, UnconstructableDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<ISecondTestDbDapperContext>());

        Assert.Contains(nameof(DapperContextOptions), exception.Message);
        Assert.Contains("parameterless constructor", exception.Message);
    }

    [Fact]
    public void SameImplementationUnderTwoInterfaces_ExplicitOptionsNames_UseSeparateConnectionStrings()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
            "ReadDb",
            options => options.ConnectionString = FirstConnectionString);
        services.AddDapperContext<ISecondTestDbDapperContext, SharedImplementationDapperContext>(
            "WriteDb",
            options => options.ConnectionString = SecondConnectionString);

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext readContext =
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        ISecondTestDbDapperContext writeContext =
            scope.ServiceProvider.GetRequiredService<ISecondTestDbDapperContext>();

        using DbConnection readConnection = readContext.GetDbConnection();
        using DbConnection writeConnection = writeContext.GetDbConnection();

        Assert.Equal(FirstConnectionString, readConnection.ConnectionString);
        Assert.Equal(SecondConnectionString, writeConnection.ConnectionString);
    }

    [Fact]
    public void ExplicitOptionsName_NoConfigure_ReadsNamedOptions()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>("ReadDb", options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>("ReadDb");

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext context =
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void ExplicitOptionsName_NoConfigure_FallsBackToDefaultOptions()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>("ReadDb");

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext context =
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();

        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void ExplicitOptionsName_ConfigureAction_EmptyConnectionString_DoesNotFallBackToDefault()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
            "ReadDb",
            _ => { });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.Equal("ReadDb", exception.OptionsName);
        Assert.Contains(exception.Failures, failure => failure.Contains("ReadDb"));
        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(SharedImplementationDapperContext).FullName!));
    }

    [Fact]
    public void AddDapperContext_ExplicitOptionsName_NullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DapperContextDependencyInjection.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
                null!,
                "ReadDb",
                _ => { }));

        Assert.Throws<ArgumentNullException>(() =>
            DapperContextDependencyInjection.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
                null!,
                "ReadDb"));
    }

    [Fact]
    public void AddDapperContext_ExplicitOptionsName_NullOptionsName_ThrowsArgumentNullException()
    {
        IServiceCollection services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() =>
            services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
                (string)null!,
                _ => { }));

        Assert.Throws<ArgumentNullException>(() =>
            services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>((string)null!));
    }

    [Fact]
    public void AddDapperContext_ExplicitOptionsName_WhitespaceOptionsName_ThrowsArgumentException()
    {
        IServiceCollection services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() =>
            services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
                "   ",
                _ => { }));

        Assert.Throws<ArgumentException>(() =>
            services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>("   "));
    }

    [Fact]
    public void AddDapperContext_ExplicitOptionsName_NullConfigureOptions_ThrowsArgumentNullException()
    {
        IServiceCollection services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() =>
            services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
                "ReadDb",
                null!));
    }

    [Fact]
    public async Task StartupValidation_ConfigureActionWithMissingConnectionString_ThrowsOptionsValidationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(_ => { });

        using ServiceProvider provider = services.BuildServiceProvider();

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => ValidateStartupAsync(provider));

        Assert.Equal(
            typeof(TestDbDapperContext).FullName ?? typeof(TestDbDapperContext).Name,
            exception.OptionsName);
        Assert.Equal(typeof(DapperContextOptions), exception.OptionsType);
        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(TestDbDapperContext).FullName!));
    }

    [Fact]
    public async Task StartupValidation_NoConfiguration_ThrowsOptionsValidationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => ValidateStartupAsync(provider));

        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(TestDbDapperContext).FullName!));
    }

    [Fact]
    public async Task StartupValidation_NoConfigureWithDefaultOptions_Succeeds()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();

        await ValidateStartupAsync(provider);
    }

    [Fact]
    public async Task StartupValidation_NoConfigureWithNamedOptions_Succeeds()
    {
        IServiceCollection services = new ServiceCollection();
        string optionsName = typeof(TestDbDapperContext).FullName
            ?? typeof(TestDbDapperContext).Name;
        services.Configure<DapperContextOptions>(optionsName, options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();

        await ValidateStartupAsync(provider);
    }

    [Fact]
    public async Task StartupValidation_ConfigureActionWithConnectionString_Succeeds()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();

        await ValidateStartupAsync(provider);
    }

    [Fact]
    public async Task StartupValidation_StrictConfigureAction_DoesNotFallBackToDefault()
    {
        IServiceCollection services = new ServiceCollection();
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(_ => { });

        using ServiceProvider provider = services.BuildServiceProvider();

        await Assert.ThrowsAsync<OptionsValidationException>(() => ValidateStartupAsync(provider));
    }

    [Fact]
    public async Task StartupValidation_ExplicitOptionsName_ValidatesEachRegistration()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, SharedImplementationDapperContext>(
            "ReadDb",
            options => options.ConnectionString = FirstConnectionString);
        services.AddDapperContext<ISecondTestDbDapperContext, SharedImplementationDapperContext>(
            "WriteDb",
            _ => { });

        using ServiceProvider provider = services.BuildServiceProvider();

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => ValidateStartupAsync(provider));

        Assert.Equal("WriteDb", exception.OptionsName);
        Assert.Equal(typeof(DapperContextOptions), exception.OptionsType);
        Assert.Contains(exception.Failures, failure => failure.Contains("WriteDb"));
        Assert.DoesNotContain(exception.Failures, failure => failure.Contains("ReadDb"));
    }

    [Fact]
    public async Task StartupValidation_MultipleMissingContexts_ReportsAllFailures()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(_ => { });
        services.AddDapperContext<ISecondTestDbDapperContext, SecondTestDbDapperContext>(_ => { });

        using ServiceProvider provider = services.BuildServiceProvider();

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => ValidateStartupAsync(provider));

        Assert.Equal(2, exception.Failures.Count());
        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(TestDbDapperContext).FullName!));
        Assert.Contains(
            exception.Failures,
            failure => failure.Contains(typeof(SecondTestDbDapperContext).FullName!));
    }

    [Fact]
    public void ContextWithMultipleOptionsConstructors_UsesRichestConstructor()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddSingleton<ITestDependency, TestDependency>();
        services.AddDapperContext<ITestDbDapperContext, OverloadedConstructorDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        OverloadedConstructorDapperContext context = Assert.IsType<OverloadedConstructorDapperContext>(
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.True(context.UsedOptionsAndDependencyConstructor);
        Assert.IsType<TestDependency>(context.Dependency);
    }

    [Fact]
    public void ContextWithPreferredConstructorAttribute_UsesMarkedConstructor()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddSingleton<ITestDependency, TestDependency>();
        services.AddDapperContext<ISecondTestDbDapperContext, PreferredConstructorDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        PreferredConstructorDapperContext context = Assert.IsType<PreferredConstructorDapperContext>(
            scope.ServiceProvider.GetRequiredService<ISecondTestDbDapperContext>());

        Assert.True(context.UsedPreferredConstructor);
    }

    [Fact]
    public void ContextWithAmbiguousOptionsConstructors_ThrowsHelpfulInvalidOperationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, AmbiguousConstructorDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.Contains("ActivatorUtilitiesConstructor", exception.Message);
    }

    [Fact]
    public void ContextWithKeyedServiceDefault_UsesDefaultWhenKeyedServiceMissing()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, KeyedDefaultConstructorDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        KeyedDefaultConstructorDapperContext context = Assert.IsType<KeyedDefaultConstructorDapperContext>(
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.Null(context.Dependency);
    }

    [Fact]
    public void ContextWithDuplicateDependencyParameters_ResolvesBothParameters()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddSingleton<ITestDependency, TestDependency>();
        services.AddDapperContext<ITestDbDapperContext, DuplicateDependencyConstructorDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        DuplicateDependencyConstructorDapperContext context = Assert.IsType<DuplicateDependencyConstructorDapperContext>(
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.IsType<TestDependency>(context.First);
        Assert.Same(context.First, context.Second);
    }

    [Fact]
    public void AbstractContext_ThrowsHelpfulInvalidOperationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, AbstractDapperContext>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());

        Assert.Contains("abstract", exception.Message);
    }

    [Fact]
    public void NoConfigure_WhitespaceNamedConnectionString_FallsBackToDefaultOptions()
    {
        IServiceCollection services = new ServiceCollection();
        string optionsName = typeof(TestDbDapperContext).FullName
            ?? typeof(TestDbDapperContext).Name;
        services.Configure<DapperContextOptions>(options =>
        {
            options.ConnectionString = FirstConnectionString;
        });
        services.Configure<DapperContextOptions>(optionsName, options =>
        {
            options.ConnectionString = "   ";
        });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        ITestDbDapperContext context = scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>();
        using DbConnection connection = context.GetDbConnection();
        Assert.Equal(FirstConnectionString, connection.ConnectionString);
    }

    [Fact]
    public void WhitespaceConnectionString_ThrowsOptionsValidationException()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(options =>
        {
            options.ConnectionString = "   ";
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        Assert.Throws<OptionsValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());
    }

    [Fact]
    public async Task StartupValidation_WithScopedConfigureDependency_Succeeds()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddScoped<ITestDependency, TestDependency>();
        services.AddOptions<DapperContextOptions>()
            .Configure<ITestDependency>((options, dependency) =>
            {
                options.ConnectionString = FirstConnectionString;
            });
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>();

        using ServiceProvider provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });
        await ValidateStartupAsync(provider);
    }

    [Fact]
    public async Task ResolutionAndStartupValidation_ReportSameFailureMessage()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDapperContext<ITestDbDapperContext, TestDbDapperContext>(_ => { });

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        OptionsValidationException resolutionException = Assert.Throws<OptionsValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<ITestDbDapperContext>());
        OptionsValidationException startupException = await Assert.ThrowsAsync<OptionsValidationException>(
            () => ValidateStartupAsync(provider));

        Assert.Equal(resolutionException.Failures, startupException.Failures);
    }

    private static async Task ValidateStartupAsync(IServiceProvider provider)
    {
        // Simulate host startup validation without taking a dependency on
        // Microsoft.Extensions.Hosting: the host runs every IAsyncStartupValidator.
        foreach (IAsyncStartupValidator validator in provider.GetServices<IAsyncStartupValidator>())
        {
            await validator.ValidateAsync(CancellationToken.None);
        }
    }
}
