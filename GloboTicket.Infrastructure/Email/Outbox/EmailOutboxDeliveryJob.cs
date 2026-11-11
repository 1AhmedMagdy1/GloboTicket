using System.Security.Cryptography;
using System.Text.Json;
using GloboTicket.Application.Contracts.Email;
using GloboTicket.Infrastructure.Persistence;
using Hangfire;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GloboTicket.Infrastructure.Email.Outbox;

[AutomaticRetry(Attempts = 0)]
public sealed class EmailOutboxDeliveryJob
{
    private static readonly TimeSpan DeliveryLease = TimeSpan.FromMinutes(10);
    private readonly ApplicationDbContext _dbContext;
    private readonly IDataProtector _protector;
    private readonly IEmailSender _emailSender;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EmailOutboxDeliveryJob> _logger;

    public EmailOutboxDeliveryJob(
        ApplicationDbContext dbContext,
        IDataProtectionProvider dataProtectionProvider,
        IEmailSender emailSender,
        TimeProvider timeProvider,
        ILogger<EmailOutboxDeliveryJob> logger)
    {
        _dbContext = dbContext;
        _protector = dataProtectionProvider.CreateProtector("GloboTicket.EmailOutbox.Payload.v1");
        _emailSender = emailSender;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task DeliverAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = await TryClaimAsync(messageId, cancellationToken);
        if (message is null)
            return;

        OutboundEmail email;
        try
        {
            var unprotectedPayload = _protector.Unprotect(message.ProtectedPayload);
            email = JsonSerializer.Deserialize<OutboundEmail>(unprotectedPayload)
                ?? throw new JsonException("The protected email payload is empty.");
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            await RecordFailureAsync(message, exception.GetType().Name, "The protected email payload could not be read.", false, cancellationToken);
            return;
        }

        try
        {
            await _emailSender.SendAsync(message.Id, email, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var deliveryException = exception as EmailDeliveryException;
            await RecordFailureAsync(
                message,
                exception.GetType().Name,
                deliveryException?.Message ?? "Email delivery failed.",
                deliveryException?.IsTransient == true,
                cancellationToken);

            _logger.LogWarning(
                "Email outbox message {OutboxMessageId} failed on attempt {AttemptCount} ({FailureType}); dead-lettered: {IsDeadLetter}.",
                message.Id,
                message.AttemptCount,
                exception.GetType().Name,
                message.Status == EmailOutboxStatus.DeadLetter);
            return;
        }

        message.Status = EmailOutboxStatus.Sent;
        message.SentAt = _timeProvider.GetUtcNow();
        message.LeaseExpiresAt = null;
        message.LastFailureType = null;
        message.LastFailureMessage = null;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<EmailOutboxMessage?> TryClaimAsync(Guid messageId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var query = _dbContext.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL"
            ? _dbContext.EmailOutboxMessages.FromSqlInterpolated($"SELECT * FROM \"EmailOutboxMessages\" WHERE \"Id\" = {messageId} FOR UPDATE")
            : _dbContext.EmailOutboxMessages.FromSqlInterpolated($"SELECT * FROM \"EmailOutboxMessages\" WHERE \"Id\" = {messageId}");
        var message = await query
            .SingleOrDefaultAsync(cancellationToken);

        if (message is null || message.Status is EmailOutboxStatus.Sent or EmailOutboxStatus.DeadLetter)
            return null;
        if (message.Status == EmailOutboxStatus.Pending && message.NextAttemptAt > now)
            return null;
        if (message.Status == EmailOutboxStatus.Processing && message.LeaseExpiresAt > now)
            return null;
        if (message.AttemptCount >= OutboxRetryPolicy.MaxAttempts)
        {
            message.Status = EmailOutboxStatus.DeadLetter;
            message.LeaseExpiresAt = null;
            message.LastFailureType = "RetryLimitReached";
            message.LastFailureMessage = "The message exhausted its delivery attempts.";
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        message.Status = EmailOutboxStatus.Processing;
        message.LeaseExpiresAt = now + DeliveryLease;
        message.AttemptCount++;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return message;
    }

    private async Task RecordFailureAsync(
        EmailOutboxMessage message,
        string failureType,
        string failureMessage,
        bool isTransient,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        message.LastFailureType = failureType;
        message.LastFailureMessage = failureMessage.Length <= 1024 ? failureMessage : failureMessage[..1024];
        message.LeaseExpiresAt = null;

        if (OutboxRetryPolicy.ShouldDeadLetter(message.AttemptCount, isTransient))
        {
            message.Status = EmailOutboxStatus.DeadLetter;
        }
        else
        {
            message.Status = EmailOutboxStatus.Pending;
            message.NextAttemptAt = now + OutboxRetryPolicy.GetDelay(message.AttemptCount);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
