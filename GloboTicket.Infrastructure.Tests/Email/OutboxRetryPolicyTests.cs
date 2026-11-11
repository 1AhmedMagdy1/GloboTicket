using GloboTicket.Infrastructure.Persistence.Repositories;

namespace GloboTicket.Infrastructure.Tests.Email;

public class OutboxRetryPolicyTests
{
    [Fact]
    public void GetDelay_UsesExponentialBackoffAndCapsTheDelay()
    {
        var policyType = typeof(UserRepository).Assembly.GetType("GloboTicket.Infrastructure.Email.Outbox.OutboxRetryPolicy");
        Assert.NotNull(policyType);
        var getDelay = policyType.GetMethod("GetDelay", [typeof(int)])!;

        var firstDelay = (TimeSpan)getDelay.Invoke(null, [1])!;
        var secondDelay = (TimeSpan)getDelay.Invoke(null, [2])!;
        var cappedDelay = (TimeSpan)getDelay.Invoke(null, [100])!;

        Assert.Equal(TimeSpan.FromSeconds(30), firstDelay);
        Assert.Equal(TimeSpan.FromSeconds(60), secondDelay);
        Assert.True(cappedDelay <= TimeSpan.FromHours(6));
    }

    [Fact]
    public void ShouldDeadLetter_WhenFailureIsPermanentOrAttemptsAreExhausted()
    {
        var policyType = typeof(UserRepository).Assembly.GetType("GloboTicket.Infrastructure.Email.Outbox.OutboxRetryPolicy");
        Assert.NotNull(policyType);
        var shouldDeadLetter = policyType.GetMethod("ShouldDeadLetter", [typeof(int), typeof(bool)])!;

        Assert.True((bool)shouldDeadLetter.Invoke(null, [1, false])!);
        Assert.False((bool)shouldDeadLetter.Invoke(null, [1, true])!);
        Assert.True((bool)shouldDeadLetter.Invoke(null, [8, true])!);
    }
}
