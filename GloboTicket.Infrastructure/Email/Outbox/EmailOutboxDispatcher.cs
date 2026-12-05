using GloboTicket.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GloboTicket.Infrastructure.Email.Outbox;

public sealed class EmailOutboxDispatcher
{
    private const int BatchSize = 50;
    private const int MaxClaimAttempts = 3;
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
        var messages = await ClaimBatchAsync(now, cancellationToken);

        foreach (var message in messages)
        {
            string jobId;
            try
            {
                jobId = _backgroundJobClient.Enqueue<EmailOutboxDeliveryJob>(
                    job => job.DeliverAsync(message.Id, CancellationToken.None));
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Could not enqueue email outbox message {OutboxMessageId} ({FailureType}); the expired lease will allow recovery.",
                    message.Id,
                    exception.GetType().Name);
                continue;
            }

            try
            {
                await _dbContext.EmailOutboxMessages
                    .Where(candidate => candidate.Id == message.Id &&
                                        candidate.Status == EmailOutboxStatus.Queued &&
                                        candidate.LeaseExpiresAt == message.LeaseExpiresAt)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(candidate => candidate.HangfireJobId, jobId), cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Email outbox job {HangfireJobId} was enqueued, but its ID could not be recorded for message {OutboxMessageId} ({FailureType}).",
                    jobId,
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

    private async Task<List<EmailOutboxMessage>> ClaimBatchAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxClaimAttempts; attempt++)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var messages = await _dbContext.EmailOutboxMessages
                    .Where(message =>
                        (message.Status == EmailOutboxStatus.Pending && message.NextAttemptAt <= now) ||
                        ((message.Status == EmailOutboxStatus.Queued || message.Status == EmailOutboxStatus.Processing) &&
                         message.LeaseExpiresAt <= now))
                    .OrderBy(message => message.CreatedAt)
                    .ThenBy(message => message.Id)
                    .Take(BatchSize)
                    .ToListAsync(cancellationToken);

                foreach (var message in messages)
                {
                    message.Status = EmailOutboxStatus.Queued;
                    message.LeaseExpiresAt = now + ScheduleLease;
                    message.HangfireJobId = null;
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();
                return messages;
            }
            catch (DbUpdateConcurrencyException exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();
                _logger.LogWarning(
                    "Email outbox batch claim conflicted on attempt {AttemptCount} ({FailureType}).",
                    attempt,
                    exception.GetType().Name);
            }
        }

        return [];
    }
}
