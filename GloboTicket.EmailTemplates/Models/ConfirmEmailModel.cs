namespace GloboTicket.EmailTemplates.Models;

public sealed record ConfirmEmailModel(string RecipientName, string ActionUrl);
