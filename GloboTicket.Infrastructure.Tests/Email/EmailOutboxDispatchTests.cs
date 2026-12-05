using GloboTicket.Application.Contracts.Email;
using GloboTicket.Infrastructure.Email;
using GloboTicket.Infrastructure.Email.Outbox;
using GloboTicket.Infrastructure.Persistence;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace GloboTicket.Infrastructure.Tests.Email;

public class EmailOutboxDispatchTests
{
    [Fact]
    public async Task Dispatcher_RequeuesExpiredScheduleLeaseAndAvoidsActiveLeaseDuplicates()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        await AddMessageAsync(testContext);
        var client = CreateJobClient();
        var dispatcher = new EmailOutboxDispatcher(testContext.DbContext, client.Object, testContext.TimeProvider, NullLogger<EmailOutboxDispatcher>.Instance);

        await dispatcher.DispatchAsync();
        await dispatcher.DispatchAsync();
        var scheduled = await testContext.DbContext.EmailOutboxMessages.SingleAsync();

        Assert.Equal(EmailOutboxStatus.Queued, scheduled.Status);
        Assert.Equal(1, client.Invocations.Count(invocation => invocation.Method.Name == nameof(IBackgroundJobClient.Create)));

        scheduled.LeaseExpiresAt = testContext.TimeProvider.GetUtcNow().AddSeconds(-1);
        await testContext.DbContext.SaveChangesAsync();
        await dispatcher.DispatchAsync();

        Assert.Equal(2, client.Invocations.Count(invocation => invocation.Method.Name == nameof(IBackgroundJobClient.Create)));
        var persistedMessage = await testContext.DbContext.EmailOutboxMessages.AsNoTracking().SingleAsync();
        Assert.NotNull(persistedMessage.HangfireJobId);
    }

    [Fact]
    public async Task Dispatcher_DoesNotStoreJobIdAfterDeliveryHasStarted()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var message = await AddMessageAsync(testContext);
        var client = new Mock<IBackgroundJobClient>();
        client.Setup(service => service.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback(() => testContext.DbContext.EmailOutboxMessages
                .Where(candidate => candidate.Id == message.Id)
                .ExecuteUpdate(setters => setters
                    .SetProperty(candidate => candidate.Status, EmailOutboxStatus.Processing)
                    .SetProperty(candidate => candidate.LeaseExpiresAt, testContext.TimeProvider.GetUtcNow().AddMinutes(10))))
            .Returns("job-id");
        var dispatcher = new EmailOutboxDispatcher(testContext.DbContext, client.Object, testContext.TimeProvider, NullLogger<EmailOutboxDispatcher>.Instance);

        await dispatcher.DispatchAsync();

        var storedMessage = await testContext.DbContext.EmailOutboxMessages.AsNoTracking().SingleAsync();
        Assert.Equal(EmailOutboxStatus.Processing, storedMessage.Status);
        Assert.Null(storedMessage.HangfireJobId);
    }

    [Fact]
    public async Task DeliveryJob_SendsOnceAndTreatsDuplicateJobAsNoOp()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var message = await AddMessageAsync(testContext);
        var sender = new Mock<IEmailSender>();
        sender.Setup(service => service.SendAsync(message.Id, It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var job = CreateDeliveryJob(testContext, sender.Object);

        await job.DeliverAsync(message.Id);
        await job.DeliverAsync(message.Id);

        var storedMessage = await testContext.DbContext.EmailOutboxMessages.SingleAsync();
        Assert.Equal(EmailOutboxStatus.Sent, storedMessage.Status);
        Assert.Equal(1, storedMessage.AttemptCount);
        sender.Verify(service => service.SendAsync(message.Id, It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeliveryJob_TransientFailureSchedulesBoundedRetry()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var message = await AddMessageAsync(testContext);
        var sender = new Mock<IEmailSender>();
        sender.Setup(service => service.SendAsync(message.Id, It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EmailDeliveryException("Temporary SMTP failure", true));
        var job = CreateDeliveryJob(testContext, sender.Object);

        await job.DeliverAsync(message.Id);

        var storedMessage = await testContext.DbContext.EmailOutboxMessages.SingleAsync();
        Assert.Equal(EmailOutboxStatus.Pending, storedMessage.Status);
        Assert.Equal(1, storedMessage.AttemptCount);
        Assert.Equal(testContext.TimeProvider.GetUtcNow().AddSeconds(30), storedMessage.NextAttemptAt);
    }

    [Fact]
    public async Task DeliveryJob_PermanentFailureIsRetainedInDeadLetterState()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var message = await AddMessageAsync(testContext);
        var sender = new Mock<IEmailSender>();
        sender.Setup(service => service.SendAsync(message.Id, It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EmailDeliveryException("SMTP rejected the message", false));
        var job = CreateDeliveryJob(testContext, sender.Object);

        await job.DeliverAsync(message.Id);

        var storedMessage = await testContext.DbContext.EmailOutboxMessages.SingleAsync();
        Assert.Equal(EmailOutboxStatus.DeadLetter, storedMessage.Status);
        Assert.Equal("EmailDeliveryException", storedMessage.LastFailureType);
        Assert.Equal("SMTP rejected the message", storedMessage.LastFailureMessage);
    }

    [Fact]
    public async Task DeliveryJob_WhenSMTPAcceptedButSentStateCannotCommit_RetryCanSendDuplicate()
    {
        var sentStateFailure = new FailOnceWhenSentInterceptor();
        await using var testContext = await EmailFlowTestContext.CreateAsync(saveChangesInterceptor: sentStateFailure);
        var message = await AddMessageAsync(testContext);
        var sender = new Mock<IEmailSender>();
        sender.Setup(service => service.SendAsync(message.Id, It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var job = CreateDeliveryJob(testContext, sender.Object);

        await Assert.ThrowsAsync<IOException>(() => job.DeliverAsync(message.Id));

        var trackedMessage = await testContext.DbContext.EmailOutboxMessages.SingleAsync();
        await testContext.DbContext.Entry(trackedMessage).ReloadAsync();
        trackedMessage.LeaseExpiresAt = testContext.TimeProvider.GetUtcNow().AddSeconds(-1);
        await testContext.DbContext.SaveChangesAsync();
        var client = CreateJobClient();
        var dispatcher = new EmailOutboxDispatcher(testContext.DbContext, client.Object, testContext.TimeProvider, NullLogger<EmailOutboxDispatcher>.Instance);
        await dispatcher.DispatchAsync();
        await CreateDeliveryJob(testContext, sender.Object).DeliverAsync(message.Id);

        sender.Verify(service => service.SendAsync(message.Id, It.IsAny<OutboundEmail>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.Equal(EmailOutboxStatus.Sent, (await testContext.DbContext.EmailOutboxMessages.SingleAsync()).Status);
    }

    private static async Task<EmailOutboxMessage> AddMessageAsync(EmailFlowTestContext testContext)
    {
        var writer = new EmailOutboxWriter(testContext.DbContext, testContext.DataProtectionProvider, testContext.TimeProvider);
        await writer.EnqueueAsync(new OutboundEmail(
            EmailTemplateType.ConfirmEmail,
            "ada@example.com",
            "Ada",
            "https://client.example/confirm-email?email=ada%40example.com&token=secret"), CancellationToken.None);
        await testContext.DbContext.SaveChangesAsync();
        return await testContext.DbContext.EmailOutboxMessages.SingleAsync();
    }

    private static Mock<IBackgroundJobClient> CreateJobClient()
    {
        var client = new Mock<IBackgroundJobClient>();
        client.Setup(service => service.Create(It.IsAny<Job>(), It.IsAny<IState>())).Returns("job-id");
        return client;
    }

    private static EmailOutboxDeliveryJob CreateDeliveryJob(EmailFlowTestContext testContext, IEmailSender sender) =>
        new(
            testContext.DbContext,
            testContext.DataProtectionProvider,
            sender,
            testContext.TimeProvider,
            NullLogger<EmailOutboxDeliveryJob>.Instance);
}

internal sealed class FailOnceWhenSentInterceptor : SaveChangesInterceptor
{
    private bool _failed;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var sentMessage = eventData.Context?.ChangeTracker.Entries<EmailOutboxMessage>()
            .Any(entry => entry.State == EntityState.Modified && entry.Entity.Status == EmailOutboxStatus.Sent) == true;
        if (!_failed && sentMessage)
        {
            _failed = true;
            throw new IOException("Simulated process failure after SMTP acceptance.");
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
