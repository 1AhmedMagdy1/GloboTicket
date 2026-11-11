using GloboTicket.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace GloboTicket.Infrastructure.Tests.Email;

public class EmailOptionsValidationTests
{
    [Fact]
    public void ClientOptions_RejectNonHttpsExternalUrlsAndPaths()
    {
        var validator = new EmailClientOptionsValidator();

        Assert.True(validator.Validate(null, new EmailClientOptions { BaseUrl = "https://app.example.com" }).Succeeded);
        Assert.True(validator.Validate(null, new EmailClientOptions { BaseUrl = "http://localhost:3000" }).Succeeded);
        Assert.False(validator.Validate(null, new EmailClientOptions { BaseUrl = "http://app.example.com" }).Succeeded);
        Assert.False(validator.Validate(null, new EmailClientOptions { BaseUrl = "https://app.example.com/path" }).Succeeded);
    }

    [Fact]
    public void SmtpOptions_RequireAValidTransportAndCredentialPair()
    {
        var validator = new SmtpOptionsValidator();
        var validOptions = new SmtpOptions
        {
            Host = "smtp.example.com",
            Port = 587,
            SenderAddress = "noreply@example.com",
            TlsMode = "StartTls",
            Username = "mailer",
            Password = "secret"
        };

        Assert.True(validator.Validate(null, validOptions).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions
        {
            Host = validOptions.Host,
            Port = validOptions.Port,
            SenderAddress = validOptions.SenderAddress,
            TlsMode = "None",
            Username = validOptions.Username,
            Password = validOptions.Password
        }).Succeeded);
        Assert.False(validator.Validate(null, new SmtpOptions
        {
            Host = validOptions.Host,
            Port = validOptions.Port,
            SenderAddress = validOptions.SenderAddress,
            TlsMode = "StartTls",
            Username = validOptions.Username
        }).Succeeded);
    }
}
