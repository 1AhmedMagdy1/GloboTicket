using GloboTicket.Application.Contracts.Email;
using GloboTicket.Application.Contracts.Persistence;
using GloboTicket.Application.Contracts.Services;
using GloboTicket.Infrastructure.Email;
using GloboTicket.Infrastructure.Persistence;
using GloboTicket.Infrastructure.Persistence.Identity;
using GloboTicket.Infrastructure.Persistence.Identity.TokenOptions;
using GloboTicket.Infrastructure.Persistence.Repositories;
using GloboTicket.Infrastructure.Persistence.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace GloboTicket.Infrastructure.Tests.Email;

internal sealed class EmailFlowTestContext : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;

    private EmailFlowTestContext(SqliteConnection connection, ServiceProvider provider, AsyncServiceScope scope)
    {
        _connection = connection;
        _provider = provider;
        _scope = scope;
        DbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        UserManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Outbox = scope.ServiceProvider.GetRequiredService<TestEmailOutbox>();
        UserRepository = scope.ServiceProvider.GetRequiredService<UserRepository>();
        DataProtectionProvider = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        TimeProvider = (MutableTimeProvider)scope.ServiceProvider.GetRequiredService<TimeProvider>();

        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        AuthService = new AuthService(
            userRepository.Object,
            UserManager,
            Options.Create(new JwtOptions()),
            DbContext,
            Outbox,
            new EmailLinkBuilder(new EmailClientOptions { BaseUrl = "https://client.example" }));
    }

    public ApplicationDbContext DbContext { get; }
    public UserManager<ApplicationUser> UserManager { get; }
    public TestEmailOutbox Outbox { get; }
    public AuthService AuthService { get; }
    public UserRepository UserRepository { get; }
    public IDataProtectionProvider DataProtectionProvider { get; }
    public MutableTimeProvider TimeProvider { get; }

    public static async Task<EmailFlowTestContext> CreateAsync(
        TimeSpan? tokenLifetime = null,
        SaveChangesInterceptor? saveChangesInterceptor = null)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().SetApplicationName("GloboTicket.Infrastructure.Tests");
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlite(connection);
            if (saveChangesInterceptor is not null)
                options.AddInterceptors(saveChangesInterceptor);
        });
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        if (tokenLifetime.HasValue)
            services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = tokenLifetime.Value);
        services.AddScoped<TestEmailOutbox>();
        services.AddScoped<IEmailOutbox>(provider => provider.GetRequiredService<TestEmailOutbox>());
        services.AddScoped<ICurrentUserService>(_ => Mock.Of<ICurrentUserService>());
        services.AddScoped<UserRepository>();
        services.AddSingleton(new MutableTimeProvider(DateTimeOffset.UtcNow));
        services.AddSingleton<TimeProvider>(provider => provider.GetRequiredService<MutableTimeProvider>());

        var provider = services.BuildServiceProvider(validateScopes: true);
        var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        return new EmailFlowTestContext(connection, provider, scope);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

internal sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private DateTimeOffset _utcNow = utcNow;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan duration) => _utcNow += duration;
}

internal sealed class TestEmailOutbox(ApplicationDbContext dbContext) : IEmailOutbox
{
    public bool ThrowOnEnqueue { get; set; }
    public int EnqueuedCount { get; private set; }

    public Task EnqueueAsync(OutboundEmail email, CancellationToken cancellationToken)
    {
        if (ThrowOnEnqueue)
            throw new InvalidOperationException("Outbox write failed.");

        EnqueuedCount++;
        dbContext.EmailOutboxMessages.Add(new EmailOutboxMessage
        {
            Id = Guid.NewGuid(),
            ProtectedPayload = "protected-test-payload",
            Status = EmailOutboxStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
            NextAttemptAt = DateTimeOffset.UtcNow
        });
        return Task.CompletedTask;
    }
}
