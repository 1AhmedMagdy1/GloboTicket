using GloboTicket.Application.Contracts.Email;
using GloboTicket.Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Razor.Templating.Core;

namespace GloboTicket.Infrastructure.Tests.Email;

public class EmailTemplateRendererTests
{
    [Fact]
    public async Task RenderAsync_ProducesHtmlEncodedAndPlainTextAlternatives()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRazorTemplating();
        using var provider = services.BuildServiceProvider();
        var renderer = new EmailTemplateRenderer(provider.GetRequiredService<IRazorTemplateEngine>());

        var result = await renderer.RenderAsync(new OutboundEmail(
            EmailTemplateType.ConfirmEmail,
            "ada@example.com",
            "<Ada & Bob>",
            "https://client.example/confirm-email?email=ada%40example.com&token=a%2Bb"));

        Assert.Contains("&lt;Ada &amp; Bob&gt;", result.HtmlBody);
        Assert.Contains("&amp;token=", result.HtmlBody);
        Assert.Contains("<Ada & Bob>", result.TextBody);
        Assert.Contains("&token=", result.TextBody);
        Assert.Equal("Confirm your GloboTicket email", result.Subject);
    }

    [Fact]
    public async Task RenderAsync_RendersPasswordResetHtmlAndTextTemplates()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRazorTemplating();
        using var provider = services.BuildServiceProvider();
        var renderer = new EmailTemplateRenderer(provider.GetRequiredService<IRazorTemplateEngine>());

        var result = await renderer.RenderAsync(new OutboundEmail(
            EmailTemplateType.ResetPassword,
            "ada@example.com",
            "Ada",
            "https://client.example/reset-password?token=reset-token"));

        Assert.Equal("Reset your GloboTicket password", result.Subject);
        Assert.Contains("Choose a new password", result.HtmlBody);
        Assert.Contains("reset-token", result.HtmlBody);
        Assert.Contains("reset-token", result.TextBody);
    }
}
