namespace GloboTicket.Infrastructure.Email;

public sealed class EmailClientOptions
{
    public const string SectionName = "Email:Client";

    public string BaseUrl { get; set; } = string.Empty;
}
