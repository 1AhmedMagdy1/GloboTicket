using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace GloboTicket.Infrastructure.Email;

public sealed class SmtpOptionsValidator : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Host) || Uri.CheckHostName(options.Host) == UriHostNameType.Unknown)
            errors.Add("Email:Smtp:Host must be a valid SMTP host name.");
        if (options.Port is < 1 or > 65535)
            errors.Add("Email:Smtp:Port must be between 1 and 65535.");
        if (!MailAddress.TryCreate(options.SenderAddress, out _))
            errors.Add("Email:Smtp:SenderAddress must be a valid email address.");
        if (options.SenderName?.Contains('\r') == true || options.SenderName?.Contains('\n') == true)
            errors.Add("Email:Smtp:SenderName must not contain line breaks.");
        if (!Enum.TryParse<MailKit.Security.SecureSocketOptions>(options.TlsMode, true, out var tlsMode) ||
            tlsMode is not (MailKit.Security.SecureSocketOptions.StartTls or
                MailKit.Security.SecureSocketOptions.SslOnConnect))
        {
            errors.Add("Email:Smtp:TlsMode must be StartTls or SslOnConnect.");
        }
        if (string.IsNullOrWhiteSpace(options.Username) != string.IsNullOrWhiteSpace(options.Password))
            errors.Add("Email:Smtp:Username and Email:Smtp:Password must be supplied together.");
        if (options.TimeoutSeconds is < 5 or > 120)
            errors.Add("Email:Smtp:TimeoutSeconds must be between 5 and 120.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
