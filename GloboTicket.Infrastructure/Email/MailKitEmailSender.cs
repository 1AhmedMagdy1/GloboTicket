using System.IO;
using System.Net.Mail;
using System.Net.Sockets;
using GloboTicket.Application.Contracts.Email;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace GloboTicket.Infrastructure.Email;

public sealed class MailKitEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    private readonly IEmailTemplateRenderer _templateRenderer;

    public MailKitEmailSender(IOptions<SmtpOptions> options, IEmailTemplateRenderer templateRenderer)
    {
        _options = options.Value;
        _templateRenderer = templateRenderer;
    }

    public async Task SendAsync(Guid messageId, OutboundEmail email, CancellationToken cancellationToken)
    {
        RenderedEmail rendered;
        try
        {
            rendered = await _templateRenderer.RenderAsync(email);
        }
        catch (Exception exception)
        {
            throw new EmailDeliveryException("The email template could not be rendered.", false, exception);
        }

        using var client = new SmtpClient
        {
            Timeout = _options.TimeoutSeconds * 1000
        };

        var accepted = false;
        try
        {
            await client.ConnectAsync(
                _options.Host,
                _options.Port,
                Enum.Parse<SecureSocketOptions>(_options.TlsMode, ignoreCase: true),
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_options.Username))
                await client.AuthenticateAsync(_options.Username, _options.Password!, cancellationToken);

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_options.SenderName, _options.SenderAddress));
            message.To.Add(MailboxAddress.Parse(email.RecipientEmail));
            message.Subject = rendered.Subject;
            message.MessageId = $"{messageId:N}@{new MailAddress(_options.SenderAddress).Host}";
            message.Body = new BodyBuilder
            {
                HtmlBody = rendered.HtmlBody,
                TextBody = rendered.TextBody
            }.ToMessageBody();

            await client.SendAsync(message, cancellationToken);
            accepted = true;
        }
        catch (SmtpCommandException exception)
        {
            var code = (int)exception.StatusCode;
            throw new EmailDeliveryException(
                $"SMTP server rejected the message with status {code}.",
                code is >= 400 and < 500,
                exception);
        }
        catch (AuthenticationException exception)
        {
            throw new EmailDeliveryException("SMTP authentication failed.", false, exception);
        }
        catch (Exception exception) when (exception is IOException or SocketException or TimeoutException or SmtpProtocolException or MailKit.ServiceNotConnectedException)
        {
            throw new EmailDeliveryException("SMTP delivery failed due to a temporary connection error.", true, exception);
        }
        finally
        {
            if (client.IsConnected)
            {
                try
                {
                    await client.DisconnectAsync(true, CancellationToken.None);
                }
                catch when (accepted)
                {
                    // SMTP accepted the message; a failed QUIT must not cause a duplicate retry.
                }
                catch
                {
                    // Preserve the original delivery failure.
                }
            }
        }
    }
}
