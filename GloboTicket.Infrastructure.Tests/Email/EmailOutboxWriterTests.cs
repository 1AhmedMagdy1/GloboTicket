using System.Text.Json;
using GloboTicket.Application.Contracts.Email;
using GloboTicket.Infrastructure.Email.Outbox;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GloboTicket.Infrastructure.Tests.Email;

public class EmailOutboxWriterTests
{
    [Fact]
    public async Task EnqueueAsync_ProtectsTheRecipientAndActionLinkAtRest()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var writer = new EmailOutboxWriter(testContext.DbContext, testContext.DataProtectionProvider, testContext.TimeProvider);
        var email = new OutboundEmail(
            EmailTemplateType.ResetPassword,
            "ada@example.com",
            "Ada",
            "https://client.example/reset-password?email=ada%40example.com&token=private-token");

        await writer.EnqueueAsync(email, CancellationToken.None);
        await testContext.DbContext.SaveChangesAsync();
        var storedPayload = (await testContext.DbContext.EmailOutboxMessages.SingleAsync()).ProtectedPayload;
        var protector = testContext.DataProtectionProvider.CreateProtector("GloboTicket.EmailOutbox.Payload.v1");
        var decryptedPayload = JsonSerializer.Deserialize<OutboundEmail>(protector.Unprotect(storedPayload));

        Assert.DoesNotContain("private-token", storedPayload);
        Assert.DoesNotContain("ada@example.com", storedPayload);
        Assert.Equal(email, decryptedPayload);
    }
}
