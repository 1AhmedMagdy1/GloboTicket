namespace GloboTicket.Infrastructure.Persistence;

public enum EmailOutboxStatus
{
    Pending,
    Queued,
    Processing,
    Sent,
    DeadLetter
}

public sealed class EmailOutboxMessage
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public string ProtectedPayload { get; set; } = string.Empty;
    public EmailOutboxStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset? LeaseExpiresAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? HangfireJobId { get; set; }
    public string? LastFailureType { get; set; }
    public string? LastFailureMessage { get; set; }
}
