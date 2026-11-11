namespace GloboTicket.Infrastructure.Email;

public sealed class SmtpOptions
{
    public const string SectionName = "Email:Smtp";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string SenderAddress { get; set; } = string.Empty;
    public string SenderName { get; set; } = "GloboTicket";
    public string TlsMode { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public int TimeoutSeconds { get; set; } = 20;
}
