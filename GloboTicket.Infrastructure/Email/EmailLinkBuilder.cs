using GloboTicket.Application.Contracts.Email;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace GloboTicket.Infrastructure.Email;

public sealed class EmailLinkBuilder : IEmailLinkBuilder
{
    private readonly Uri _clientBaseUri;

    public EmailLinkBuilder(EmailClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            !(baseUri.Scheme == Uri.UriSchemeHttps || (baseUri.Scheme == Uri.UriSchemeHttp && baseUri.IsLoopback)) ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment) ||
            baseUri.AbsolutePath != "/")
        {
            throw new InvalidOperationException("Email client BaseUrl must be an absolute origin URL with no path, query, or fragment.");
        }

        _clientBaseUri = baseUri;
    }

    public string BuildConfirmationLink(string email, string token) =>
        BuildLink("confirm-email", email, token);

    public string BuildPasswordResetLink(string email, string token) =>
        BuildLink("reset-password", email, token);

    private string BuildLink(string route, string email, string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        var target = new Uri(_clientBaseUri, route);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        return QueryHelpers.AddQueryString(target.ToString(), new Dictionary<string, string?>
        {
            ["email"] = email,
            ["token"] = encodedToken
        });
    }
}
