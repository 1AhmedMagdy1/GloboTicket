using GloboTicket.Application.Contracts.Email;
using GloboTicket.EmailTemplates.Models;
using Razor.Templating.Core;

namespace GloboTicket.Infrastructure.Email;

public interface IEmailTemplateRenderer
{
    Task<RenderedEmail> RenderAsync(OutboundEmail email);
}

public sealed class EmailTemplateRenderer(IRazorTemplateEngine razorTemplateEngine) : IEmailTemplateRenderer
{
    public async Task<RenderedEmail> RenderAsync(OutboundEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);

        return email.TemplateType switch
        {
            EmailTemplateType.ConfirmEmail => await RenderConfirmationAsync(email),
            EmailTemplateType.ResetPassword => await RenderPasswordResetAsync(email),
            _ => throw new InvalidOperationException($"Unsupported email template type: {email.TemplateType}.")
        };
    }

    private async Task<RenderedEmail> RenderConfirmationAsync(OutboundEmail email)
    {
        var model = new ConfirmEmailModel(email.RecipientName, email.ActionUrl);
        var html = await razorTemplateEngine.RenderPartialAsync("/Views/Emails/ConfirmEmailHtml.cshtml", model);
        var text = await razorTemplateEngine.RenderPartialAsync("/Views/Emails/ConfirmEmailText.cshtml", model);
        return new RenderedEmail("Confirm your GloboTicket email", html, text);
    }

    private async Task<RenderedEmail> RenderPasswordResetAsync(OutboundEmail email)
    {
        var model = new ResetPasswordModel(email.RecipientName, email.ActionUrl);
        var html = await razorTemplateEngine.RenderPartialAsync("/Views/Emails/ResetPasswordHtml.cshtml", model);
        var text = await razorTemplateEngine.RenderPartialAsync("/Views/Emails/ResetPasswordText.cshtml", model);
        return new RenderedEmail("Reset your GloboTicket password", html, text);
    }
}
