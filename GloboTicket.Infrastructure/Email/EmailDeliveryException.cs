namespace GloboTicket.Infrastructure.Email;

public sealed class EmailDeliveryException : Exception
{
    public EmailDeliveryException(string message, bool isTransient, Exception? innerException = null)
        : base(message, innerException)
    {
        IsTransient = isTransient;
    }

    public bool IsTransient { get; }
}
