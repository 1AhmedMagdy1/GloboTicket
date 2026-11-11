using GloboTicket.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GloboTicket.Infrastructure.Email.Outbox;

public sealed class EmailOutboxDispatcher
{
    private const int BatchSize = 50;
    private static readonly TimeSpan ScheduleLease = TimeSpan.FromMinutes(2);
    private readonly ApplicationDbContext _dbContext;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EmailOutboxDispatcher> _logger;

    public EmailOutboxDispatcher(
        ApplicationDbContext dbContext,
        IBackgroundJobClient backgroundJobClient,
        TimeProvider timeProvider,
        ILogger<EmailOutboxDispatcher> logger)
    {
        _dbContext = dbContext;
        _backgroundJobClient = backgroundJobClient;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task DispatchAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        List<EmailOutboxMessage> messages;
        await using (var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            var lockClause = _dbContext.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL"
                ? " FOR UPDATE SKIP LOCKED"
                : string.Empty;
            var selectSql = """
                SELECT * FROM "EmailOutboxMessages"
                WHERE ("Status" = 'Pending' AND "NextAttemptAt" <= {0})
                   OR ("Status" IN ('Queued', 'Processing') AND "LeaseExpiresAt" <= {0})
                ORDER BY "CreatedAt"
                LIMIT {1}
                """ + lockClause;
            messages = await _dbContext.EmailOutboxMessages
                .FromSqlRaw(selectSql, now, BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var message in messages)
            {
                message.Status = EmailOutboxStatus.Queued;
                message.LeaseExpiresAt = now + ScheduleLease;
                message.HangfireJobId = null;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        foreach (var message in messages)
        {
            try
            {
                var jobId = _backgroundJobClient.Enqueue<EmailOutboxDeliveryJob>(
                    job => job.DeliverAsync(message.Id, CancellationToken.None));
                message.HangfireJobId = jobId;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Could not enqueue email outbox message {OutboxMessageId} ({FailureType}); the expired lease will allow recovery.",
                    message.Id,
                    exception.GetType().Name);
            }
        }

        var pendingCount = await _dbContext.EmailOutboxMessages.LongCountAsync(
            message => message.Status == EmailOutboxStatus.Pending ||
                       message.Status == EmailOutboxStatus.Queued ||
                       message.Status == EmailOutboxStatus.Processing,
            cancellationToken);
        var deadLetterCount = await _dbContext.EmailOutboxMessages.LongCountAsync(
            message => message.Status == EmailOutboxStatus.DeadLetter,
            cancellationToken);
        var activeMessages = _dbContext.EmailOutboxMessages
            .Where(message => message.Status == EmailOutboxStatus.Pending ||
                              message.Status == EmailOutboxStatus.Queued ||
                              message.Status == EmailOutboxStatus.Processing);
        DateTimeOffset? oldestPendingAt;
        if (_dbContext.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
        {
            oldestPendingAt = await activeMessages
                .OrderBy(message => message.CreatedAt)
                .Select(message => (DateTimeOffset?)message.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
        else
        {
            var createdAtValues = await activeMessages.Select(message => message.CreatedAt).ToListAsync(cancellationToken);
            oldestPendingAt = createdAtValues.Count == 0 ? null : createdAtValues.Min();
        }
        var backlogAge = oldestPendingAt is null ? TimeSpan.Zero : now - oldestPendingAt.Value;

        _logger.LogInformation(
            "Email outbox dispatch completed. Active messages: {ActiveCount}; oldest age: {BacklogAge}; dead-letter messages: {DeadLetterCount}.",
            pendingCount,
            backlogAge,
            deadLetterCount);
    }
}
