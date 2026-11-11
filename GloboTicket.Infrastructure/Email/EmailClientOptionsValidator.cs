using Microsoft.Extensions.Options;

namespace GloboTicket.Infrastructure.Email;

public sealed class EmailClientOptionsValidator : IValidateOptions<EmailClientOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailClientOptions options)
    {
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
            return ValidateOptionsResult.Fail("Email:Client:BaseUrl must be an absolute URL.");

        if (!(baseUri.Scheme == Uri.UriSchemeHttps || (baseUri.Scheme == Uri.UriSchemeHttp && baseUri.IsLoopback)) ||
            string.IsNullOrWhiteSpace(baseUri.Host) ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment) ||
            baseUri.AbsolutePath != "/")
        {
            return ValidateOptionsResult.Fail("Email:Client:BaseUrl must be an HTTPS origin (HTTP is allowed only for loopback development URLs), without credentials, path, query, or fragment.");
        }

        return ValidateOptionsResult.Success;
    }
}
