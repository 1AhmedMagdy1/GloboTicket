using System.Text.Json;
using GloboTicket.Application.Contracts.Email;
using GloboTicket.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;

namespace GloboTicket.Infrastructure.Email.Outbox;

public sealed class EmailOutboxWriter : IEmailOutbox
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _timeProvider;

    public EmailOutboxWriter(ApplicationDbContext dbContext, IDataProtectionProvider dataProtectionProvider, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _protector = dataProtectionProvider.CreateProtector("GloboTicket.EmailOutbox.Payload.v1");
        _timeProvider = timeProvider;
    }

    public Task EnqueueAsync(OutboundEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var now = _timeProvider.GetUtcNow();
        _dbContext.EmailOutboxMessages.Add(new EmailOutboxMessage
        {
            Id = Guid.NewGuid(),
            ProtectedPayload = _protector.Protect(JsonSerializer.Serialize(email)),
            Status = EmailOutboxStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now,
            AttemptCount = 0
        });

        return Task.CompletedTask;
    }
}
