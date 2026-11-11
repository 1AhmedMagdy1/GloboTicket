namespace GloboTicket.Application.Contracts.Email;

public enum EmailTemplateType
{
    ConfirmEmail = 0,
    ResetPassword = 1
}

public sealed record OutboundEmail(
    EmailTemplateType TemplateType,
    string RecipientEmail,
    string RecipientName,
    string ActionUrl);

public interface IEmailOutbox
{
    Task EnqueueAsync(OutboundEmail email, CancellationToken cancellationToken);
}

public interface IEmailLinkBuilder
{
    string BuildConfirmationLink(string email, string token);
    string BuildPasswordResetLink(string email, string token);
}
