using Hangfire;
using Microsoft.Extensions.Hosting;

namespace GloboTicket.Infrastructure.Email.Outbox;

public sealed class EmailOutboxRecurringJobRegistrar : IHostedService
{
    private readonly IRecurringJobManager _recurringJobManager;

    public EmailOutboxRecurringJobRegistrar(IRecurringJobManager recurringJobManager)
    {
        _recurringJobManager = recurringJobManager;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _recurringJobManager.AddOrUpdate<EmailOutboxDispatcher>(
            "email-outbox-dispatcher",
            dispatcher => dispatcher.DispatchAsync(CancellationToken.None),
            Cron.Minutely);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
