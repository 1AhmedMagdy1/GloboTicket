using GloboTicket.Application.Contracts.Email;

namespace GloboTicket.Infrastructure.Email;

public interface IEmailSender
{
    Task SendAsync(Guid messageId, OutboundEmail email, CancellationToken cancellationToken);
}
