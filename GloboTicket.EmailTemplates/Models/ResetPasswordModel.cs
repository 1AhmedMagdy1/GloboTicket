namespace GloboTicket.EmailTemplates.Models;

public sealed record ResetPasswordModel(string RecipientName, string ActionUrl);
