using GloboTicket.Application.Common;
using MediatR;

namespace GloboTicket.Application.Features.Authentication.ForgotPassword;

public sealed record ForgotPasswordCommand : IRequest<Result<bool>>
{
    public string Email { get; init; } = string.Empty;
}
