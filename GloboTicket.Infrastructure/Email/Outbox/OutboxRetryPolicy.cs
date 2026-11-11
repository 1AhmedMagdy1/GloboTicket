namespace GloboTicket.Infrastructure.Email.Outbox;

public static class OutboxRetryPolicy
{
    public const int MaxAttempts = 8;
    private static readonly TimeSpan MaxDelay = TimeSpan.FromHours(6);

    public static TimeSpan GetDelay(int attempt)
    {
        if (attempt < 1)
            throw new ArgumentOutOfRangeException(nameof(attempt), "Attempt numbers start at 1.");

        var multiplier = Math.Pow(2, Math.Min(attempt - 1, 20));
        return TimeSpan.FromSeconds(Math.Min(30 * multiplier, MaxDelay.TotalSeconds));
    }

    public static bool ShouldDeadLetter(int attempt, bool isTransient) =>
        !isTransient || attempt >= MaxAttempts;
}
